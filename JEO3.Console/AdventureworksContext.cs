using JEO3;
using JEO3.dbo;
using JEO3.HumanResources;
using JEO3.Person;
using JEO3.Production;
using JEO3.Purchasing;
using JEO3.Sales;
using System;
using System.Collections.Generic;
namespace JEO3
{
    public class GeneratedDbContext
    {
        public virtual ICollection<JEO3.dbo.AWBuildVersion> AWBuildVersions { get; set; }
        public virtual ICollection<JEO3.dbo.DatabaseLog> DatabaseLogs { get; set; }
        public virtual ICollection<JEO3.dbo.ErrorLog> ErrorLogs { get; set; }
        public virtual ICollection<JEO3.dbo.ExceptionLog> ExceptionLogs { get; set; }
        public virtual ICollection<JEO3.dbo.MonitorInstance> MonitorInstances { get; set; }
        public virtual ICollection<JEO3.HumanResources.Department> Departments { get; set; }
        public virtual ICollection<JEO3.HumanResources.Employee> Employees { get; set; }
        public virtual ICollection<JEO3.HumanResources.EmployeeDepartmentHistory> EmployeeDepartmentHistories { get; set; }
        public virtual ICollection<JEO3.HumanResources.EmployeePayHistory> EmployeePayHistories { get; set; }
        public virtual ICollection<JEO3.HumanResources.JobCandidate> JobCandidates { get; set; }
        public virtual ICollection<JEO3.HumanResources.Shift> Shifts { get; set; }
        public virtual ICollection<JEO3.Person.Address> Addresses { get; set; }
        public virtual ICollection<JEO3.Person.AddressType> AddressTypes { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntity> BusinessEntities { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityAddress> BusinessEntityAddresses { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityContact> BusinessEntityContacts { get; set; }
        public virtual ICollection<JEO3.Person.ContactType> ContactTypes { get; set; }
        public virtual ICollection<JEO3.Person.CountryRegion> CountryRegions { get; set; }
        public virtual ICollection<JEO3.Person.EmailAddressEntity> EmailAddressEntities { get; set; }
        public virtual ICollection<JEO3.Person.Password> Passwords { get; set; }
        public virtual ICollection<JEO3.Person.Person> Persons { get; set; }
        public virtual ICollection<JEO3.Person.PersonPhone> PersonPhones { get; set; }
        public virtual ICollection<JEO3.Person.PhoneNumberType> PhoneNumberTypes { get; set; }
        public virtual ICollection<JEO3.Person.StateProvince> StateProvinces { get; set; }
        public virtual ICollection<JEO3.Production.BillOfMaterials> BillOfMaterialses { get; set; }
        public virtual ICollection<JEO3.Production.Culture> Cultures { get; set; }
        public virtual ICollection<JEO3.Production.DocumentEntity> DocumentEntities { get; set; }
        public virtual ICollection<JEO3.Production.Illustration> Illustrations { get; set; }
        public virtual ICollection<JEO3.Production.Location> Locations { get; set; }
        public virtual ICollection<JEO3.Production.Product> Products { get; set; }
        public virtual ICollection<JEO3.Production.ProductCategory> ProductCategories { get; set; }
        public virtual ICollection<JEO3.Production.ProductCostHistory> ProductCostHistories { get; set; }
        public virtual ICollection<JEO3.Production.ProductDescription> ProductDescriptions { get; set; }
        public virtual ICollection<JEO3.Production.ProductDocument> ProductDocuments { get; set; }
        public virtual ICollection<JEO3.Production.ProductInventory> ProductInventories { get; set; }
        public virtual ICollection<JEO3.Production.ProductListPriceHistory> ProductListPriceHistories { get; set; }
        public virtual ICollection<JEO3.Production.ProductModel> ProductModels { get; set; }
        public virtual ICollection<JEO3.Production.ProductModelIllustration> ProductModelIllustrations { get; set; }
        public virtual ICollection<JEO3.Production.ProductModelProductDescriptionCulture> ProductModelProductDescriptionCultures { get; set; }
        public virtual ICollection<JEO3.Production.ProductPhoto> ProductPhotos { get; set; }
        public virtual ICollection<JEO3.Production.ProductProductPhoto> ProductProductPhotos { get; set; }
        public virtual ICollection<JEO3.Production.ProductReview> ProductReviews { get; set; }
        public virtual ICollection<JEO3.Production.ProductSubcategory> ProductSubcategories { get; set; }
        public virtual ICollection<JEO3.Production.ScrapReason> ScrapReasons { get; set; }
        public virtual ICollection<JEO3.Production.TransactionHistory> TransactionHistories { get; set; }
        public virtual ICollection<JEO3.Production.TransactionHistoryArchive> TransactionHistoryArchives { get; set; }
        public virtual ICollection<JEO3.Production.UnitMeasure> UnitMeasures { get; set; }
        public virtual ICollection<JEO3.Production.WorkOrder> WorkOrders { get; set; }
        public virtual ICollection<JEO3.Production.WorkOrderRouting> WorkOrderRoutings { get; set; }
        public virtual ICollection<JEO3.Purchasing.ProductVendor> ProductVendors { get; set; }
        public virtual ICollection<JEO3.Purchasing.PurchaseOrderDetail> PurchaseOrderDetails { get; set; }
        public virtual ICollection<JEO3.Purchasing.PurchaseOrderHeader> PurchaseOrderHeaders { get; set; }
        public virtual ICollection<JEO3.Purchasing.ShipMethod> ShipMethods { get; set; }
        public virtual ICollection<JEO3.Purchasing.Vendor> Vendors { get; set; }
        public virtual ICollection<JEO3.Sales.CountryRegionCurrency> CountryRegionCurrencies { get; set; }
        public virtual ICollection<JEO3.Sales.CreditCard> CreditCards { get; set; }
        public virtual ICollection<JEO3.Sales.Currency> Currencies { get; set; }
        public virtual ICollection<JEO3.Sales.CurrencyRate> CurrencyRates { get; set; }
        public virtual ICollection<JEO3.Sales.Customer> Customers { get; set; }
        public virtual ICollection<JEO3.Sales.PersonCreditCard> PersonCreditCards { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderDetail> SalesOrderDetails { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> SalesOrderHeaders { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeaderSalesReason> SalesOrderHeaderSalesReasons { get; set; }
        public virtual ICollection<JEO3.Sales.SalesPerson> SalesPersons { get; set; }
        public virtual ICollection<JEO3.Sales.SalesPersonQuotaHistory> SalesPersonQuotaHistories { get; set; }
        public virtual ICollection<JEO3.Sales.SalesReason> SalesReasons { get; set; }
        public virtual ICollection<JEO3.Sales.SalesTaxRate> SalesTaxRates { get; set; }
        public virtual ICollection<JEO3.Sales.SalesTerritory> SalesTerritories { get; set; }
        public virtual ICollection<JEO3.Sales.SalesTerritoryHistory> SalesTerritoryHistories { get; set; }
        public virtual ICollection<JEO3.Sales.ShoppingCartItem> ShoppingCartItems { get; set; }
        public virtual ICollection<JEO3.Sales.SpecialOffer> SpecialOffers { get; set; }
        public virtual ICollection<JEO3.Sales.SpecialOfferProduct> SpecialOfferProducts { get; set; }
        public virtual ICollection<JEO3.Sales.Store> Stores { get; set; }
    }
}


namespace JEO3
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class JeoParentAttribute : Attribute { }
}

namespace JEO3
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class JeoTable : Attribute
    {
        public string Name { get; set; }
        public string Schema { get; set; } = "dbo";
    }
}

namespace JEO3
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class JeoKey : Attribute
    {
        public string Name { get; set; } = string.Empty;
        public bool IsPrimaryKey { get; set; }
        public bool IsForeignKey { get; set; }
        public bool IsDbGenerated { get; set; } // e.g., IDENTITY or Default values
    }
}
namespace JEO3.dbo
{
    using JEO3;
    [JeoTable(Schema = "dbo", Name = "AWBuildVersion")]
    public class AWBuildVersion
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public byte SystemInformationID { get; set; }
        public string DatabaseVersion { get; set; }
        public DateTime VersionDate { get; set; }
        public DateTime ModifiedDate { get; set; }
    }
}


namespace JEO3.dbo
{
    using JEO3;
    [JeoTable(Schema = "dbo", Name = "DatabaseLog")]
    public class DatabaseLog
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int DatabaseLogID { get; set; }
        public DateTime PostTime { get; set; }
        public string DatabaseUser { get; set; } // UDT Type: sysname
        public string Event { get; set; } // UDT Type: sysname
        public string Schema { get; set; } // UDT Type: sysname
        public string Object { get; set; } // UDT Type: sysname
        public string TSQL { get; set; }
        public string XmlEvent { get; set; }
    }
}


namespace JEO3.dbo
{
    using JEO3;
    [JeoTable(Schema = "dbo", Name = "ErrorLog")]
    public class ErrorLog
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ErrorLogID { get; set; }
        public DateTime ErrorTime { get; set; }
        public string UserName { get; set; } // UDT Type: sysname
        public int ErrorNumber { get; set; }
        public int? ErrorSeverity { get; set; }
        public int? ErrorState { get; set; }
        public string ErrorProcedure { get; set; }
        public int? ErrorLine { get; set; }
        public string ErrorMessage { get; set; }
    }
}


namespace JEO3.dbo
{
    using JEO3;
    [JeoTable(Schema = "dbo", Name = "ExceptionLog")]
    public class ExceptionLog
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public long Id { get; set; }
        public DateTime? TimeStamp { get; set; }
        public string UserName { get; set; }
        public string Type { get; set; }
        public string Namespace { get; set; }
        public string Class { get; set; }
        public string Method { get; set; }
        public string LineNumber { get; set; }
        public string Message { get; set; }
        public string AttemptedMethod { get; set; }
        public string AttemptedMethodReturnType { get; set; }
        public string AttemptedMethodSignature { get; set; }
        public string ClassFullName { get; set; }
        public string StackTrace { get; set; }
        public string AssemblyFilePath { get; set; }
        public string AssemblyVersion { get; set; }
    }
}


namespace JEO3.dbo
{
    using JEO3;
    [JeoTable(Schema = "dbo", Name = "MonitorInstance")]
    public class MonitorInstance
    {
        [JeoKey(IsPrimaryKey = true)]
        public long Id { get; set; }
        public string UserName { get; set; }
        public string MachineName { get; set; }
        public string ApiBaseUrl { get; set; }
        public DateTime? TimestampLastRegistered { get; set; }
        public DateTime? TimestampLastActive { get; set; }
    }
}


namespace JEO3.HumanResources
{
    using JEO3;
    [JeoTable(Schema = "HumanResources", Name = "Department")]
    public class Department
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public short DepartmentID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public string GroupName { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.HumanResources.EmployeeDepartmentHistory> EmployeeDepartmentHistorys { get; set; }
    }
}


namespace JEO3.HumanResources
{
    using JEO3;
    using JEO3.Production;
    using JEO3.Purchasing;
    using JEO3.Sales;
    using JEO3.Person;
    [JeoTable(Schema = "HumanResources", Name = "Employee")]
    public class Employee
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        public string NationalIDNumber { get; set; }
        public string LoginID { get; set; }
        // SKIPPED [UserDefined/Unmapped]: OrganizationNode - UserTypeName=, UserTypeId=128, SystemTypeId=240, SystemDataType=
        public short? OrganizationLevel { get; set; }
        public string JobTitle { get; set; }
        public DateTime BirthDate { get; set; }
        public string MaritalStatus { get; set; }
        public string Gender { get; set; }
        public DateTime HireDate { get; set; }
        public bool SalariedFlag { get; set; } // UDT Type: Flag
        public short VacationHours { get; set; }
        public short SickLeaveHours { get; set; }
        public bool CurrentFlag { get; set; } // UDT Type: Flag
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Person Person { get; set; }
        public virtual ICollection<JEO3.HumanResources.EmployeeDepartmentHistory> EmployeeDepartmentHistorys { get; set; }
        public virtual ICollection<JEO3.HumanResources.EmployeePayHistory> EmployeePayHistorys { get; set; }
        public virtual ICollection<JEO3.HumanResources.JobCandidate> JobCandidates { get; set; }
        public virtual ICollection<JEO3.Production.DocumentEntity> Documents { get; set; }
        public virtual ICollection<JEO3.Purchasing.PurchaseOrderHeader> PurchaseOrderHeaders { get; set; }
        public virtual ICollection<JEO3.Sales.SalesPerson> SalesPersons { get; set; }
    }
}


namespace JEO3.HumanResources
{
    using JEO3;
    [JeoTable(Schema = "HumanResources", Name = "EmployeeDepartmentHistory")]
    public class EmployeeDepartmentHistory
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public short DepartmentID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public byte ShiftID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.HumanResources.Department Department { get; set; }
        public virtual JEO3.HumanResources.Employee Employee { get; set; }
        public virtual JEO3.HumanResources.Shift Shift { get; set; }
    }
}


namespace JEO3.HumanResources
{
    using JEO3;
    [JeoTable(Schema = "HumanResources", Name = "EmployeePayHistory")]
    public class EmployeePayHistory
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public DateTime RateChangeDate { get; set; }
        public decimal Rate { get; set; }
        public byte PayFrequency { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.HumanResources.Employee Employee { get; set; }
    }
}


namespace JEO3.HumanResources
{
    using JEO3;
    [JeoTable(Schema = "HumanResources", Name = "JobCandidate")]
    public class JobCandidate
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int JobCandidateID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? BusinessEntityID { get; set; }
        public string Resume { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.HumanResources.Employee Employee { get; set; }
    }
}


namespace JEO3.HumanResources
{
    using JEO3;
    [JeoTable(Schema = "HumanResources", Name = "Shift")]
    public class Shift
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public byte ShiftID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.HumanResources.EmployeeDepartmentHistory> EmployeeDepartmentHistorys { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    using JEO3.Sales;
    [JeoTable(Schema = "Person", Name = "Address")]
    public class Address
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int AddressID { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string City { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int StateProvinceID { get; set; }
        public string PostalCode { get; set; }
        // SKIPPED [UserDefined/Unmapped]: SpatialLocation - UserTypeName=, UserTypeId=130, SystemTypeId=240, SystemDataType=
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.StateProvince StateProvince { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityAddress> BusinessEntityAddresss { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> BillToAddressSalesOrderHeaders { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> ShipToAddressSalesOrderHeaders { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "AddressType")]
    public class AddressType
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int AddressTypeID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityAddress> BusinessEntityAddresss { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    using JEO3.Purchasing;
    using JEO3.Sales;
    [JeoTable(Schema = "Person", Name = "BusinessEntity")]
    public class BusinessEntity
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int BusinessEntityID { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityAddress> BusinessEntityAddresss { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityContact> BusinessEntityContacts { get; set; }
        public virtual ICollection<JEO3.Person.Person> Persons { get; set; }
        public virtual ICollection<JEO3.Purchasing.Vendor> Vendors { get; set; }
        public virtual ICollection<JEO3.Sales.Store> Stores { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "BusinessEntityAddress")]
    public class BusinessEntityAddress
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int AddressID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int AddressTypeID { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Address Address { get; set; }
        public virtual JEO3.Person.AddressType AddressType { get; set; }
        public virtual JEO3.Person.BusinessEntity BusinessEntity { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "BusinessEntityContact")]
    public class BusinessEntityContact
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int PersonID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ContactTypeID { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.BusinessEntity BusinessEntity { get; set; }
        public virtual JEO3.Person.ContactType ContactType { get; set; }
        public virtual JEO3.Person.Person Person { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "ContactType")]
    public class ContactType
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ContactTypeID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityContact> BusinessEntityContacts { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    using JEO3.Sales;
    [JeoTable(Schema = "Person", Name = "CountryRegion")]
    public class CountryRegion
    {
        [JeoKey(IsPrimaryKey = true)]
        public string CountryRegionCode { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Person.StateProvince> StateProvinces { get; set; }
        public virtual ICollection<JEO3.Sales.CountryRegionCurrency> CountryRegionCurrencys { get; set; }
        public virtual ICollection<JEO3.Sales.SalesTerritory> SalesTerritorys { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "EmailAddress")]
    public class EmailAddressEntity
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int EmailAddressID { get; set; }
        public string EmailAddress { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Person Person { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "Password")]
    public class Password
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        public string PasswordHash { get; set; }
        public string PasswordSalt { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Person Person { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    using JEO3.HumanResources;
    using JEO3.Sales;
    [JeoTable(Schema = "Person", Name = "Person")]
    public class Person
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        public string PersonType { get; set; }
        public bool NameStyle { get; set; } // UDT Type: NameStyle
        public string Title { get; set; }
        public string FirstName { get; set; } // UDT Type: Name
        public string MiddleName { get; set; } // UDT Type: Name
        public string LastName { get; set; } // UDT Type: Name
        public string Suffix { get; set; }
        public int EmailPromotion { get; set; }
        public string AdditionalContactInfo { get; set; }
        public string Demographics { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.BusinessEntity BusinessEntity { get; set; }
        public virtual ICollection<JEO3.HumanResources.Employee> Employees { get; set; }
        public virtual ICollection<JEO3.Person.BusinessEntityContact> BusinessEntityContacts { get; set; }
        public virtual ICollection<JEO3.Person.EmailAddressEntity> EmailAddresss { get; set; }
        public virtual ICollection<JEO3.Person.Password> Passwords { get; set; }
        public virtual ICollection<JEO3.Person.PersonPhone> PersonPhones { get; set; }
        public virtual ICollection<JEO3.Sales.Customer> Customers { get; set; }
        public virtual ICollection<JEO3.Sales.PersonCreditCard> PersonCreditCards { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "PersonPhone")]
    public class PersonPhone
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public string PhoneNumber { get; set; } // UDT Type: Phone
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int PhoneNumberTypeID { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Person Person { get; set; }
        public virtual JEO3.Person.PhoneNumberType PhoneNumberType { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    [JeoTable(Schema = "Person", Name = "PhoneNumberType")]
    public class PhoneNumberType
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int PhoneNumberTypeID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Person.PersonPhone> PersonPhones { get; set; }
    }
}


namespace JEO3.Person
{
    using JEO3;
    using JEO3.Sales;
    [JeoTable(Schema = "Person", Name = "StateProvince")]
    public class StateProvince
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int StateProvinceID { get; set; }
        public string StateProvinceCode { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string CountryRegionCode { get; set; }
        public bool IsOnlyStateProvinceFlag { get; set; } // UDT Type: Flag
        public string Name { get; set; } // UDT Type: Name
        [JeoKey(IsForeignKey = true)]
        public int TerritoryID { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.CountryRegion CountryRegion { get; set; }
        public virtual JEO3.Sales.SalesTerritory SalesTerritory { get; set; }
        public virtual ICollection<JEO3.Person.Address> Addresss { get; set; }
        public virtual ICollection<JEO3.Sales.SalesTaxRate> SalesTaxRates { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "BillOfMaterials")]
    public class BillOfMaterials
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int BillOfMaterialsID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? ProductAssemblyID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ComponentID { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string UnitMeasureCode { get; set; }
        public short BOMLevel { get; set; }
        public decimal PerAssemblyQty { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Component { get; set; }
        public virtual JEO3.Production.Product ProductAssembly { get; set; }
        public virtual JEO3.Production.UnitMeasure UnitMeasure { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "Culture")]
    public class Culture
    {
        [JeoKey(IsPrimaryKey = true)]
        public string CultureID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.ProductModelProductDescriptionCulture> ProductModelProductDescriptionCultures { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    using JEO3.HumanResources;
    [JeoTable(Schema = "Production", Name = "Document")]
    public class DocumentEntity
    {
        // SKIPPED [UserDefined/Unmapped]: DocumentNode - UserTypeName=, UserTypeId=128, SystemTypeId=240, SystemDataType=
        [JeoKey(IsPrimaryKey = true)]
        public string DocumentNode { get; set; }
        public short? DocumentLevel { get; set; }
        public string Title { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int Owner { get; set; }
        public bool FolderFlag { get; set; }
        public string FileName { get; set; }
        public string FileExtension { get; set; }
        public string Revision { get; set; }
        public int ChangeNumber { get; set; }
        public byte Status { get; set; }
        public string DocumentSummary { get; set; }
        public byte[] Document { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.HumanResources.Employee Employee { get; set; }
        public virtual ICollection<JEO3.Production.ProductDocument> ProductDocuments { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "Illustration")]
    public class Illustration
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int IllustrationID { get; set; }
        public string Diagram { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.ProductModelIllustration> ProductModelIllustrations { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "Location")]
    public class Location
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public short LocationID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public decimal CostRate { get; set; }
        public decimal Availability { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.ProductInventory> ProductInventorys { get; set; }
        public virtual ICollection<JEO3.Production.WorkOrderRouting> WorkOrderRoutings { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    using JEO3.Purchasing;
    using JEO3.Sales;
    [JeoTable(Schema = "Production", Name = "Product")]
    public class Product
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ProductID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public string ProductNumber { get; set; }
        public bool MakeFlag { get; set; } // UDT Type: Flag
        public bool FinishedGoodsFlag { get; set; } // UDT Type: Flag
        public string Color { get; set; }
        public short SafetyStockLevel { get; set; }
        public short ReorderPoint { get; set; }
        public decimal StandardCost { get; set; }
        public decimal ListPrice { get; set; }
        public string Size { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string SizeUnitMeasureCode { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string WeightUnitMeasureCode { get; set; }
        public decimal? Weight { get; set; }
        public int DaysToManufacture { get; set; }
        public string ProductLine { get; set; }
        public string Class { get; set; }
        public string Style { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? ProductSubcategoryID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? ProductModelID { get; set; }
        public DateTime SellStartDate { get; set; }
        public DateTime? SellEndDate { get; set; }
        public DateTime? DiscontinuedDate { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.ProductModel ProductModel { get; set; }
        public virtual JEO3.Production.ProductSubcategory ProductSubcategory { get; set; }
        public virtual JEO3.Production.UnitMeasure SizeUnitMeasureCodeNav { get; set; }
        public virtual JEO3.Production.UnitMeasure WeightUnitMeasureCodeNav { get; set; }
        public virtual ICollection<JEO3.Production.BillOfMaterials> ComponentBillOfMaterialss { get; set; }
        public virtual ICollection<JEO3.Production.BillOfMaterials> ProductAssemblyBillOfMaterialss { get; set; }
        public virtual ICollection<JEO3.Production.ProductCostHistory> ProductCostHistorys { get; set; }
        public virtual ICollection<JEO3.Production.ProductDocument> ProductDocuments { get; set; }
        public virtual ICollection<JEO3.Production.ProductInventory> ProductInventorys { get; set; }
        public virtual ICollection<JEO3.Production.ProductListPriceHistory> ProductListPriceHistorys { get; set; }
        public virtual ICollection<JEO3.Production.ProductProductPhoto> ProductProductPhotos { get; set; }
        public virtual ICollection<JEO3.Production.ProductReview> ProductReviews { get; set; }
        public virtual ICollection<JEO3.Production.TransactionHistory> TransactionHistorys { get; set; }
        public virtual ICollection<JEO3.Production.WorkOrder> WorkOrders { get; set; }
        public virtual ICollection<JEO3.Purchasing.ProductVendor> ProductVendors { get; set; }
        public virtual ICollection<JEO3.Purchasing.PurchaseOrderDetail> PurchaseOrderDetails { get; set; }
        public virtual ICollection<JEO3.Sales.ShoppingCartItem> ShoppingCartItems { get; set; }
        public virtual ICollection<JEO3.Sales.SpecialOfferProduct> SpecialOfferProducts { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductCategory")]
    public class ProductCategory
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ProductCategoryID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.ProductSubcategory> ProductSubcategorys { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductCostHistory")]
    public class ProductCostHistory
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal StandardCost { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductDescription")]
    public class ProductDescription
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ProductDescriptionID { get; set; }
        public string Description { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.ProductModelProductDescriptionCulture> ProductModelProductDescriptionCultures { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductDocument")]
    public class ProductDocument
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string DocumentNode { get; set; }
        // SKIPPED [UserDefined/Unmapped]: DocumentNode - UserTypeName=, UserTypeId=128, SystemTypeId=240, SystemDataType=
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.DocumentEntity DocumentEntity { get; set; }
        public virtual JEO3.Production.Product Product { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductInventory")]
    public class ProductInventory
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public short LocationID { get; set; }
        public string Shelf { get; set; }
        public byte Bin { get; set; }
        public short Quantity { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Location Location { get; set; }
        public virtual JEO3.Production.Product Product { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductListPriceHistory")]
    public class ProductListPriceHistory
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal ListPrice { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductModel")]
    public class ProductModel
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ProductModelID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public string CatalogDescription { get; set; }
        public string Instructions { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.Product> Products { get; set; }
        public virtual ICollection<JEO3.Production.ProductModelIllustration> ProductModelIllustrations { get; set; }
        public virtual ICollection<JEO3.Production.ProductModelProductDescriptionCulture> ProductModelProductDescriptionCultures { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductModelIllustration")]
    public class ProductModelIllustration
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductModelID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int IllustrationID { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Illustration Illustration { get; set; }
        public virtual JEO3.Production.ProductModel ProductModel { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductModelProductDescriptionCulture")]
    public class ProductModelProductDescriptionCulture
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductModelID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductDescriptionID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public string CultureID { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Culture Culture { get; set; }
        public virtual JEO3.Production.ProductDescription ProductDescription { get; set; }
        public virtual JEO3.Production.ProductModel ProductModel { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductPhoto")]
    public class ProductPhoto
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ProductPhotoID { get; set; }
        public byte[] ThumbNailPhoto { get; set; }
        public string ThumbnailPhotoFileName { get; set; }
        public byte[] LargePhoto { get; set; }
        public string LargePhotoFileName { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.ProductProductPhoto> ProductProductPhotos { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductProductPhoto")]
    public class ProductProductPhoto
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductPhotoID { get; set; }
        public bool Primary { get; set; } // UDT Type: Flag
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
        public virtual JEO3.Production.ProductPhoto ProductPhoto { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductReview")]
    public class ProductReview
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ProductReviewID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ProductID { get; set; }
        public string ReviewerName { get; set; } // UDT Type: Name
        public DateTime ReviewDate { get; set; }
        public string EmailAddress { get; set; }
        public int Rating { get; set; }
        public string Comments { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ProductSubcategory")]
    public class ProductSubcategory
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ProductSubcategoryID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ProductCategoryID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.ProductCategory ProductCategory { get; set; }
        public virtual ICollection<JEO3.Production.Product> Products { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "ScrapReason")]
    public class ScrapReason
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public short ScrapReasonID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.WorkOrder> WorkOrders { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "TransactionHistory")]
    public class TransactionHistory
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int TransactionID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ProductID { get; set; }
        public int ReferenceOrderID { get; set; }
        public int ReferenceOrderLineID { get; set; }
        public DateTime TransactionDate { get; set; }
        public string TransactionType { get; set; }
        public int Quantity { get; set; }
        public decimal ActualCost { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "TransactionHistoryArchive")]
    public class TransactionHistoryArchive
    {
        [JeoKey(IsPrimaryKey = true)]
        public int TransactionID { get; set; }
        public int ProductID { get; set; }
        public int ReferenceOrderID { get; set; }
        public int ReferenceOrderLineID { get; set; }
        public DateTime TransactionDate { get; set; }
        public string TransactionType { get; set; }
        public int Quantity { get; set; }
        public decimal ActualCost { get; set; }
        public DateTime ModifiedDate { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    using JEO3.Purchasing;
    [JeoTable(Schema = "Production", Name = "UnitMeasure")]
    public class UnitMeasure
    {
        [JeoKey(IsPrimaryKey = true)]
        public string UnitMeasureCode { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Production.BillOfMaterials> BillOfMaterialss { get; set; }
        public virtual ICollection<JEO3.Production.Product> SizeUnitMeasureCodeProducts { get; set; }
        public virtual ICollection<JEO3.Production.Product> WeightUnitMeasureCodeProducts { get; set; }
        public virtual ICollection<JEO3.Purchasing.ProductVendor> ProductVendors { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "WorkOrder")]
    public class WorkOrder
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int WorkOrderID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ProductID { get; set; }
        public int OrderQty { get; set; }
        public int StockedQty { get; set; }
        public short ScrappedQty { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime DueDate { get; set; }
        [JeoKey(IsForeignKey = true)]
        public short? ScrapReasonID { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
        public virtual JEO3.Production.ScrapReason ScrapReason { get; set; }
        public virtual ICollection<JEO3.Production.WorkOrderRouting> WorkOrderRoutings { get; set; }
    }
}


namespace JEO3.Production
{
    using JEO3;
    [JeoTable(Schema = "Production", Name = "WorkOrderRouting")]
    public class WorkOrderRouting
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int WorkOrderID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public short OperationSequence { get; set; }
        [JeoKey(IsForeignKey = true)]
        public short LocationID { get; set; }
        public DateTime ScheduledStartDate { get; set; }
        public DateTime ScheduledEndDate { get; set; }
        public DateTime? ActualStartDate { get; set; }
        public DateTime? ActualEndDate { get; set; }
        public decimal? ActualResourceHrs { get; set; }
        public decimal PlannedCost { get; set; }
        public decimal? ActualCost { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Location Location { get; set; }
        public virtual JEO3.Production.WorkOrder WorkOrder { get; set; }
    }
}


namespace JEO3.Purchasing
{
    using JEO3;
    using JEO3.Production;
    [JeoTable(Schema = "Purchasing", Name = "ProductVendor")]
    public class ProductVendor
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        public int AverageLeadTime { get; set; }
        public decimal StandardPrice { get; set; }
        public decimal? LastReceiptCost { get; set; }
        public DateTime? LastReceiptDate { get; set; }
        public int MinOrderQty { get; set; }
        public int MaxOrderQty { get; set; }
        public int? OnOrderQty { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string UnitMeasureCode { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
        public virtual JEO3.Production.UnitMeasure UnitMeasure { get; set; }
        public virtual JEO3.Purchasing.Vendor Vendor { get; set; }
    }
}


namespace JEO3.Purchasing
{
    using JEO3;
    using JEO3.Production;
    [JeoTable(Schema = "Purchasing", Name = "PurchaseOrderDetail")]
    public class PurchaseOrderDetail
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int PurchaseOrderID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int PurchaseOrderDetailID { get; set; }
        public DateTime DueDate { get; set; }
        public short OrderQty { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ProductID { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public decimal ReceivedQty { get; set; }
        public decimal RejectedQty { get; set; }
        public decimal StockedQty { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
        public virtual JEO3.Purchasing.PurchaseOrderHeader PurchaseOrderHeader { get; set; }
    }
}


namespace JEO3.Purchasing
{
    using JEO3;
    using JEO3.HumanResources;
    [JeoTable(Schema = "Purchasing", Name = "PurchaseOrderHeader")]
    public class PurchaseOrderHeader
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int PurchaseOrderID { get; set; }
        public byte RevisionNumber { get; set; }
        public byte Status { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int EmployeeID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int VendorID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ShipMethodID { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? ShipDate { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal Freight { get; set; }
        public decimal TotalDue { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.HumanResources.Employee Employee { get; set; }
        public virtual JEO3.Purchasing.ShipMethod ShipMethod { get; set; }
        public virtual JEO3.Purchasing.Vendor Vendor { get; set; }
        public virtual ICollection<JEO3.Purchasing.PurchaseOrderDetail> PurchaseOrderDetails { get; set; }
    }
}


namespace JEO3.Purchasing
{
    using JEO3;
    using JEO3.Sales;
    [JeoTable(Schema = "Purchasing", Name = "ShipMethod")]
    public class ShipMethod
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ShipMethodID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public decimal ShipBase { get; set; }
        public decimal ShipRate { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Purchasing.PurchaseOrderHeader> PurchaseOrderHeaders { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> SalesOrderHeaders { get; set; }
    }
}


namespace JEO3.Purchasing
{
    using JEO3;
    using JEO3.Person;
    [JeoTable(Schema = "Purchasing", Name = "Vendor")]
    public class Vendor
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        public string AccountNumber { get; set; } // UDT Type: AccountNumber
        public string Name { get; set; } // UDT Type: Name
        public byte CreditRating { get; set; }
        public bool PreferredVendorStatus { get; set; } // UDT Type: Flag
        public bool ActiveFlag { get; set; } // UDT Type: Flag
        public string PurchasingWebServiceURL { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.BusinessEntity BusinessEntity { get; set; }
        public virtual ICollection<JEO3.Purchasing.ProductVendor> ProductVendors { get; set; }
        public virtual ICollection<JEO3.Purchasing.PurchaseOrderHeader> PurchaseOrderHeaders { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Person;
    [JeoTable(Schema = "Sales", Name = "CountryRegionCurrency")]
    public class CountryRegionCurrency
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public string CountryRegionCode { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public string CurrencyCode { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.CountryRegion CountryRegion { get; set; }
        public virtual JEO3.Sales.Currency Currency { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "CreditCard")]
    public class CreditCard
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int CreditCardID { get; set; }
        public string CardType { get; set; }
        public string CardNumber { get; set; }
        public byte ExpMonth { get; set; }
        public short ExpYear { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Sales.PersonCreditCard> PersonCreditCards { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> SalesOrderHeaders { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "Currency")]
    public class Currency
    {
        [JeoKey(IsPrimaryKey = true)]
        public string CurrencyCode { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Sales.CountryRegionCurrency> CountryRegionCurrencys { get; set; }
        public virtual ICollection<JEO3.Sales.CurrencyRate> FromCurrencyCodeCurrencyRates { get; set; }
        public virtual ICollection<JEO3.Sales.CurrencyRate> ToCurrencyCodeCurrencyRates { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "CurrencyRate")]
    public class CurrencyRate
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int CurrencyRateID { get; set; }
        public DateTime CurrencyRateDate { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string FromCurrencyCode { get; set; }
        [JeoKey(IsForeignKey = true)]
        public string ToCurrencyCode { get; set; }
        public decimal AverageRate { get; set; }
        public decimal EndOfDayRate { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Sales.Currency FromCurrencyCodeNav { get; set; }
        public virtual JEO3.Sales.Currency ToCurrencyCodeNav { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> SalesOrderHeaders { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Person;
    [JeoTable(Schema = "Sales", Name = "Customer")]
    public class Customer
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int CustomerID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? PersonID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? StoreID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? TerritoryID { get; set; }
        public string AccountNumber { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Person Person { get; set; }
        public virtual JEO3.Sales.SalesTerritory SalesTerritory { get; set; }
        public virtual JEO3.Sales.Store Store { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> SalesOrderHeaders { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Person;
    [JeoTable(Schema = "Sales", Name = "PersonCreditCard")]
    public class PersonCreditCard
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int CreditCardID { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Person Person { get; set; }
        public virtual JEO3.Sales.CreditCard CreditCard { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "SalesOrderDetail")]
    public class SalesOrderDetail
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int SalesOrderID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int SalesOrderDetailID { get; set; }
        public string CarrierTrackingNumber { get; set; }
        public short OrderQty { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ProductID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int SpecialOfferID { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitPriceDiscount { get; set; }
        public decimal LineTotal { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Sales.SalesOrderHeader SalesOrderHeader { get; set; }
        public virtual JEO3.Sales.SpecialOfferProduct SpecialOfferProduct { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Person;
    using JEO3.Purchasing;
    [JeoTable(Schema = "Sales", Name = "SalesOrderHeader")]
    public class SalesOrderHeader
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int SalesOrderID { get; set; }
        public byte RevisionNumber { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ShipDate { get; set; }
        public byte Status { get; set; }
        public bool OnlineOrderFlag { get; set; } // UDT Type: Flag
        public string SalesOrderNumber { get; set; }
        public string PurchaseOrderNumber { get; set; } // UDT Type: OrderNumber
        public string AccountNumber { get; set; } // UDT Type: AccountNumber
        [JeoKey(IsForeignKey = true)]
        public int CustomerID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? SalesPersonID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? TerritoryID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int BillToAddressID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ShipToAddressID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ShipMethodID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? CreditCardID { get; set; }
        public string CreditCardApprovalCode { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? CurrencyRateID { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmt { get; set; }
        public decimal Freight { get; set; }
        public decimal TotalDue { get; set; }
        public string Comment { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.Address BillToAddress { get; set; }
        public virtual JEO3.Person.Address ShipToAddress { get; set; }
        public virtual JEO3.Purchasing.ShipMethod ShipMethod { get; set; }
        public virtual JEO3.Sales.CreditCard CreditCard { get; set; }
        public virtual JEO3.Sales.CurrencyRate CurrencyRate { get; set; }
        public virtual JEO3.Sales.Customer Customer { get; set; }
        public virtual JEO3.Sales.SalesPerson SalesPerson { get; set; }
        public virtual JEO3.Sales.SalesTerritory SalesTerritory { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderDetail> SalesOrderDetails { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeaderSalesReason> SalesOrderHeaderSalesReasons { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "SalesOrderHeaderSalesReason")]
    public class SalesOrderHeaderSalesReason
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int SalesOrderID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int SalesReasonID { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Sales.SalesOrderHeader SalesOrderHeader { get; set; }
        public virtual JEO3.Sales.SalesReason SalesReason { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.HumanResources;
    [JeoTable(Schema = "Sales", Name = "SalesPerson")]
    public class SalesPerson
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int? TerritoryID { get; set; }
        public decimal? SalesQuota { get; set; }
        public decimal Bonus { get; set; }
        public decimal CommissionPct { get; set; }
        public decimal SalesYTD { get; set; }
        public decimal SalesLastYear { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.HumanResources.Employee Employee { get; set; }
        public virtual JEO3.Sales.SalesTerritory SalesTerritory { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> SalesOrderHeaders { get; set; }
        public virtual ICollection<JEO3.Sales.SalesPersonQuotaHistory> SalesPersonQuotaHistorys { get; set; }
        public virtual ICollection<JEO3.Sales.SalesTerritoryHistory> SalesTerritoryHistorys { get; set; }
        public virtual ICollection<JEO3.Sales.Store> Stores { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "SalesPersonQuotaHistory")]
    public class SalesPersonQuotaHistory
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public DateTime QuotaDate { get; set; }
        public decimal SalesQuota { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Sales.SalesPerson SalesPerson { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "SalesReason")]
    public class SalesReason
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int SalesReasonID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public string ReasonType { get; set; } // UDT Type: Name
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeaderSalesReason> SalesOrderHeaderSalesReasons { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Person;
    [JeoTable(Schema = "Sales", Name = "SalesTaxRate")]
    public class SalesTaxRate
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int SalesTaxRateID { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int StateProvinceID { get; set; }
        public byte TaxType { get; set; }
        public decimal TaxRate { get; set; }
        public string Name { get; set; } // UDT Type: Name
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.StateProvince StateProvince { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Person;
    [JeoTable(Schema = "Sales", Name = "SalesTerritory")]
    public class SalesTerritory
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int TerritoryID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        [JeoKey(IsForeignKey = true)]
        public string CountryRegionCode { get; set; }
        public string Group { get; set; }
        public decimal SalesYTD { get; set; }
        public decimal SalesLastYear { get; set; }
        public decimal CostYTD { get; set; }
        public decimal CostLastYear { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.CountryRegion CountryRegion { get; set; }
        public virtual ICollection<JEO3.Person.StateProvince> StateProvinces { get; set; }
        public virtual ICollection<JEO3.Sales.Customer> Customers { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderHeader> SalesOrderHeaders { get; set; }
        public virtual ICollection<JEO3.Sales.SalesPerson> SalesPersons { get; set; }
        public virtual ICollection<JEO3.Sales.SalesTerritoryHistory> SalesTerritoryHistorys { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "SalesTerritoryHistory")]
    public class SalesTerritoryHistory
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int TerritoryID { get; set; }
        [JeoKey(IsPrimaryKey = true)]
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Sales.SalesPerson SalesPerson { get; set; }
        public virtual JEO3.Sales.SalesTerritory SalesTerritory { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Production;
    [JeoTable(Schema = "Sales", Name = "ShoppingCartItem")]
    public class ShoppingCartItem
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int ShoppingCartItemID { get; set; }
        public string ShoppingCartID { get; set; }
        public int Quantity { get; set; }
        [JeoKey(IsForeignKey = true)]
        public int ProductID { get; set; }
        public DateTime DateCreated { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    [JeoTable(Schema = "Sales", Name = "SpecialOffer")]
    public class SpecialOffer
    {
        [JeoKey(IsPrimaryKey = true, IsDbGenerated = true)]
        public int SpecialOfferID { get; set; }
        public string Description { get; set; }
        public decimal DiscountPct { get; set; }
        public string Type { get; set; }
        public string Category { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int MinQty { get; set; }
        public int? MaxQty { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        public virtual ICollection<JEO3.Sales.SpecialOfferProduct> SpecialOfferProducts { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Production;
    [JeoTable(Schema = "Sales", Name = "SpecialOfferProduct")]
    public class SpecialOfferProduct
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int SpecialOfferID { get; set; }
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int ProductID { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Production.Product Product { get; set; }
        public virtual JEO3.Sales.SpecialOffer SpecialOffer { get; set; }
        public virtual ICollection<JEO3.Sales.SalesOrderDetail> SalesOrderDetails { get; set; }
    }
}


namespace JEO3.Sales
{
    using JEO3;
    using JEO3.Person;
    [JeoTable(Schema = "Sales", Name = "Store")]
    public class Store
    {
        [JeoKey(IsPrimaryKey = true, IsForeignKey = true)]
        public int BusinessEntityID { get; set; }
        public string Name { get; set; } // UDT Type: Name
        [JeoKey(IsForeignKey = true)]
        public int? SalesPersonID { get; set; }
        public string Demographics { get; set; }
        public Guid rowguid { get; set; }
        public DateTime ModifiedDate { get; set; }
        [JeoParent]
        public virtual JEO3.Person.BusinessEntity BusinessEntity { get; set; }
        public virtual JEO3.Sales.SalesPerson SalesPerson { get; set; }
        public virtual ICollection<JEO3.Sales.Customer> Customers { get; set; }
    }
}


