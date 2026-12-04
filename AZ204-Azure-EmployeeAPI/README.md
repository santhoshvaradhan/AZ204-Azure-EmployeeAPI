
Folder Structure : 

AZ204-Azure-EmployeeAPI
|
+-- Controllers
|   +-- EmployeesController.cs
|   +-- FilesController.cs
|
+-- Models
|   +-- Employee.cs
|
+-- Repositories
|   +-- IEmployeeRepository.cs
|   +-- EmployeeRepository.cs
|
+-- Services
|   +-- IEmployeeService.cs
|   +-- EmployeeService.cs
|   +-- EmployeeOperationResult.cs
|
+-- Data
|
+-- appsettings.json
|
+-- Program.cs

Separation of concerns

- Controllers handle HTTP concerns and map service results to API responses.
- Services contain employee workflows and business validation.
- Repositories contain EF Core queries and persistence details.

Concepts 

AZ204-EmployeeManagementAPI
│
├── EmployeeManagementAPI
├── Azure SQL Database
├── Azure Blob Storage
├── Azure Key Vault
├── Microsoft Entra ID
├── Azure App Service
├── GitHub Actions
└── Application Insights


**Azure Sql Database :**

**What is Region ?**
Region is a geographical area that contains one or more data centers. 
Each region is isolated from other regions to provide high availability and disaster recovery.
When you create an Azure SQL Database, you can choose the region where your database will be hosted. 
This choice can affect latency, compliance, and availability.

ex: If your application is primarily used by users in the United States, 
you might choose to host your database in the East US or West US region.

**What is Zone ?**
Zone is a physically separate location within an Azure region. 
Each zone has its own power, cooling, and networking.

ex: If you want to ensure that your database remains available even if one zone goes down, 
you can deploy your database across multiple zones within the same region.

**What is group of region?**
Group of region is a collection of regions that are connected to each other through low-latency links.

ex: If you want to ensure that your database remains available even if an entire region goes down,
 you can deploy your database across multiple regions within the same group of regions.

 **Backup storage redundancy**
 1.Local-redundant storage (LRS): 
 LRS replicates your data three times within a single data center in the primary region. 
 This provides protection against local hardware failures, but does not protect against data center-level failures or regional outages.

 2. Zone-redundant storage (ZRS):
 ZRS replicates your data across multiple availability zones within the primary region.

 3. Geo-redundant storage (GRS):
 GRS replicates your data to a secondary region that is hundreds of miles away from the primary region.

 4. Geo-zone-redundant storage (GZRS):
 GZRS replicates your data across multiple availability zones in the primary region, 
 and also replicates it to a secondary region that is hundreds of miles away from the primary region.

