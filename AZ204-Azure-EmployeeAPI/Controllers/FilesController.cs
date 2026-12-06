using AZ204_Azure_EmployeeAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace AZ204_Azure_EmployeeAPI.Controllers;

/// <summary>
/// CRUD operations on files stored in Azure Blob Storage.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
	private const long MaxFileSizeBytes = 5 * 1024 * 1024;
	private const string InvalidFileNameMessage = "Invalid file name.";
	private readonly IBlobStorageService _blobStorageService;

	public FilesController(IBlobStorageService blobStorageService)
	{
		_blobStorageService = blobStorageService;
	}

	/// <summary>
	/// Uploads a new file (max 5 MB).
	/// </summary>
	/// <response code="201">File created.</response>
	/// <response code="400">Invalid file or file name.</response>
	/// <response code="409">A file with the same name already exists.</response>
	[HttpPost("upload")]
	[Consumes("multipart/form-data")]
	[RequestSizeLimit(MaxFileSizeBytes + 1024 * 1024)]
	[ProducesResponseType(typeof(FileInfoDto), StatusCodes.Status201Created)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status409Conflict)]
	public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
	{
		if (ValidateFile(file) is { } error)
		{
			return error;
		}

		await using var stream = file.OpenReadStream();
		var result = await _blobStorageService.UploadAsync(Path.GetFileName(file.FileName), stream, file.ContentType, cancellationToken);

		return result.Status switch
		{
			FileOperationStatus.Success => CreatedAtAction(nameof(Download), new { fileName = result.Value!.FileName }, result.Value),
			FileOperationStatus.AlreadyExists => Conflict($"File '{file.FileName}' already exists."),
			_ => BadRequest(InvalidFileNameMessage)
		};
	}

	/// <summary>
	/// Lists all files.
	/// </summary>
	[HttpGet]
	[ProducesResponseType(typeof(IReadOnlyList<FileInfoDto>), StatusCodes.Status200OK)]
	public async Task<IActionResult> List(CancellationToken cancellationToken) =>
		Ok(await _blobStorageService.ListAsync(cancellationToken));

	/// <summary>
	/// Downloads a file.
	/// </summary>
	/// <response code="200">Returns the file content.</response>
	/// <response code="400">Invalid file name.</response>
	/// <response code="404">File not found.</response>
	[HttpGet("download/{fileName}")]
	[ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> Download(string fileName, CancellationToken cancellationToken)
	{
		var result = await _blobStorageService.DownloadAsync(fileName, cancellationToken);

		return result.Status switch
		{
			FileOperationStatus.Success => File(result.Value!.Content, result.Value.ContentType, result.Value.FileName),
			FileOperationStatus.NotFound => NotFound(),
			_ => BadRequest(InvalidFileNameMessage)
		};
	}

	/// <summary>
	/// Replaces the content of an existing file (max 5 MB).
	/// </summary>
	/// <response code="200">File updated.</response>
	/// <response code="400">Invalid file or file name.</response>
	/// <response code="404">File not found.</response>
	[HttpPut("{fileName}")]
	[Consumes("multipart/form-data")]
	[RequestSizeLimit(MaxFileSizeBytes + 1024 * 1024)]
	[ProducesResponseType(typeof(FileInfoDto), StatusCodes.Status200OK)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> Update(string fileName, IFormFile file, CancellationToken cancellationToken)
	{
		if (ValidateFile(file) is { } error)
		{
			return error;
		}

		await using var stream = file.OpenReadStream();
		var result = await _blobStorageService.UpdateAsync(fileName, stream, file.ContentType, cancellationToken);

		return result.Status switch
		{
			FileOperationStatus.Success => Ok(result.Value),
			FileOperationStatus.NotFound => NotFound(),
			_ => BadRequest(InvalidFileNameMessage)
		};
	}

	/// <summary>
	/// Deletes a file.
	/// </summary>
	/// <response code="204">File deleted.</response>
	/// <response code="400">Invalid file name.</response>
	/// <response code="404">File not found.</response>
	[HttpDelete("{fileName}")]
	[ProducesResponseType(StatusCodes.Status204NoContent)]
	[ProducesResponseType(StatusCodes.Status400BadRequest)]
	[ProducesResponseType(StatusCodes.Status404NotFound)]
	public async Task<IActionResult> Delete(string fileName, CancellationToken cancellationToken)
	{
		var result = await _blobStorageService.DeleteAsync(fileName, cancellationToken);

		return result.Status switch
		{
			FileOperationStatus.Success => NoContent(),
			FileOperationStatus.NotFound => NotFound(),
			_ => BadRequest(InvalidFileNameMessage)
		};
	}

	private BadRequestObjectResult? ValidateFile(IFormFile? file)
	{
		if (file is null || file.Length == 0)
		{
			return BadRequest("A non-empty file is required.");
		}

		return file.Length > MaxFileSizeBytes ? BadRequest("File size must not exceed 5 MB.") : null;
	}
}
