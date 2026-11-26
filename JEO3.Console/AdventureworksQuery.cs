using System;
using System.Collections.Generic;
using System.Text;

namespace JEO3.Console
{
    internal class AdventureworksQuery
    {
        public const string Query = @"
---
-- TABLE: SalesOrderDetail
---
-- GRAPH EXECUTION SUMMARY
--    Unique Tables in Query: 67
--    Total Tables Instances: 67 (66 Joins computed)
---
-- TRAVERSAL SUMMARY
--    Nodes Visited: 67
--    Maximum Depth: 5
--    Average Depth: 3.2836
--    Hit Depth Limit: NO
---
--    o   \ o /  _ o         __|    \ /     |__        o _  \ o /   o
--   /|\    |     /\   ___\o   \o    |    o/    o/__   /\     |    /|\
--   / \   / \   | \  /)  |    ( \  /o\  / )    |  (\  / |   / \   / \
-------------------------------------------------------------------------------------------------------------------
SELECT TOP 1000                                                                                                  --
-------------------------------------------------------------------------------------------------------------------
    SOD.SalesOrderID, SOD.SalesOrderDetailID, SOD.CarrierTrackingNumber, SOD.OrderQty, SOD.ProductID, SOD.SpecialOfferID, SOD.UnitPrice, SOD.UnitPriceDiscount, SOD.LineTotal, SOD.rowguid, SOD.ModifiedDate,
    -- ^^ SalesOrderDetail [ROOT]
    SOP.SpecialOfferID, SOP.ProductID, SOP.rowguid, SOP.ModifiedDate,
    -- ^^ SpecialOfferProduct (SalesOrderDetail -> SpecialOfferProduct)
    SO.SpecialOfferID, SO.Description, SO.DiscountPct, SO.Type, SO.Category, SO.StartDate, SO.EndDate, SO.MinQty, SO.MaxQty, SO.rowguid, SO.ModifiedDate,
    -- ^^ SpecialOffer (SalesOrderDetail -> SpecialOfferProduct -> SpecialOffer)
    P.ProductID, P.Name, P.ProductNumber, P.MakeFlag, P.FinishedGoodsFlag, P.Color, P.SafetyStockLevel, P.ReorderPoint, P.StandardCost, P.ListPrice, P.Size, P.SizeUnitMeasureCode, P.WeightUnitMeasureCode, P.Weight, P.DaysToManufacture, P.ProductLine, P.Class, P.Style, P.ProductSubcategoryID, P.ProductModelID, P.SellStartDate, P.SellEndDate, P.DiscontinuedDate, P.rowguid, P.ModifiedDate,
    -- ^^ Product    (SalesOrderDetail -> SpecialOfferProduct -> Product)
    PS.ProductSubcategoryID, PS.ProductCategoryID, PS.Name, PS.rowguid, PS.ModifiedDate,
    -- ^^ ProductSubcategory (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductSubcategory)
    PC.ProductCategoryID, PC.Name, PC.rowguid, PC.ModifiedDate,
    -- ^^ ProductCategory (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductSubcategory -> ProductCategory)
    UM.UnitMeasureCode, UM.Name, UM.ModifiedDate,
    -- ^^ UnitMeasure (SalesOrderDetail -> SpecialOfferProduct -> Product -> UnitMeasure)
    PM.ProductModelID, PM.Name, PM.CatalogDescription, PM.Instructions, PM.rowguid, PM.ModifiedDate,
    -- ^^ ProductModel (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductModel)
    SOH.SalesOrderID, SOH.RevisionNumber, SOH.OrderDate, SOH.DueDate, SOH.ShipDate, SOH.Status, SOH.OnlineOrderFlag, SOH.SalesOrderNumber, SOH.PurchaseOrderNumber, SOH.AccountNumber, SOH.CustomerID, SOH.SalesPersonID, SOH.TerritoryID, SOH.BillToAddressID, SOH.ShipToAddressID, SOH.ShipMethodID, SOH.CreditCardID, SOH.CreditCardApprovalCode, SOH.CurrencyRateID, SOH.SubTotal, SOH.TaxAmt, SOH.Freight, SOH.TotalDue, SOH.Comment, SOH.rowguid, SOH.ModifiedDate,
    -- ^^ SalesOrderHeader (SalesOrderDetail -> SalesOrderHeader)
    SM.ShipMethodID, SM.Name, SM.ShipBase, SM.ShipRate, SM.rowguid, SM.ModifiedDate,
    -- ^^ ShipMethod (SalesOrderDetail -> SalesOrderHeader -> ShipMethod)
    ST.TerritoryID, ST.Name, ST.CountryRegionCode, ST.[Group], ST.SalesYTD, ST.SalesLastYear, ST.CostYTD, ST.CostLastYear, ST.rowguid, ST.ModifiedDate,
    -- ^^ SalesTerritory (SalesOrderDetail -> SalesOrderHeader -> SalesTerritory)
    CR.CountryRegionCode, CR.Name, CR.ModifiedDate,
    -- ^^ CountryRegion (SalesOrderDetail -> SalesOrderHeader -> SalesTerritory -> CountryRegion)
    SP.BusinessEntityID, SP.TerritoryID, SP.SalesQuota, SP.Bonus, SP.CommissionPct, SP.SalesYTD, SP.SalesLastYear, SP.rowguid, SP.ModifiedDate,
    -- ^^ SalesPerson (SalesOrderDetail -> SalesOrderHeader -> SalesPerson)
    E.BusinessEntityID, E.NationalIDNumber, E.LoginID, E.OrganizationNode, E.OrganizationLevel, E.JobTitle, E.BirthDate, E.MaritalStatus, E.Gender, E.HireDate, E.SalariedFlag, E.VacationHours, E.SickLeaveHours, E.CurrentFlag, E.rowguid, E.ModifiedDate,
    -- ^^ Employee   (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> Employee)
    CRU.CurrencyRateID, CRU.CurrencyRateDate, CRU.FromCurrencyCode, CRU.ToCurrencyCode, CRU.AverageRate, CRU.EndOfDayRate, CRU.ModifiedDate,
    -- ^^ CurrencyRate (SalesOrderDetail -> SalesOrderHeader -> CurrencyRate)
    C.CurrencyCode, C.Name, C.ModifiedDate,
    -- ^^ Currency   (SalesOrderDetail -> SalesOrderHeader -> CurrencyRate -> Currency)
    CC.CreditCardID, CC.CardType, CC.CardNumber, CC.ExpMonth, CC.ExpYear, CC.ModifiedDate,
    -- ^^ CreditCard (SalesOrderDetail -> SalesOrderHeader -> CreditCard)
    A.AddressID, A.AddressLine1, A.AddressLine2, A.City, A.StateProvinceID, A.PostalCode, A.SpatialLocation, A.rowguid, A.ModifiedDate,
    -- ^^ Address    (SalesOrderDetail -> SalesOrderHeader -> Address)
    SPT.StateProvinceID, SPT.StateProvinceCode, SPT.CountryRegionCode, SPT.IsOnlyStateProvinceFlag, SPT.Name, SPT.TerritoryID, SPT.rowguid, SPT.ModifiedDate,
    -- ^^ StateProvince (SalesOrderDetail -> SalesOrderHeader -> Address -> StateProvince)
    CU.CustomerID, CU.PersonID, CU.StoreID, CU.TerritoryID, CU.AccountNumber, CU.rowguid, CU.ModifiedDate,
    -- ^^ Customer   (SalesOrderDetail -> SalesOrderHeader -> Customer)
    S.BusinessEntityID, S.Name, S.SalesPersonID, S.Demographics, S.rowguid, S.ModifiedDate,
    -- ^^ Store      (SalesOrderDetail -> SalesOrderHeader -> Customer -> Store)
    BE.BusinessEntityID, BE.rowguid, BE.ModifiedDate,
    -- ^^ BusinessEntity (SalesOrderDetail -> SalesOrderHeader -> Customer -> Store -> BusinessEntity)
    PE.BusinessEntityID, PE.PersonType, PE.NameStyle, PE.Title, PE.FirstName, PE.MiddleName, PE.LastName, PE.Suffix, PE.EmailPromotion, PE.AdditionalContactInfo, PE.Demographics, PE.rowguid, PE.ModifiedDate,
    -- ^^ Person     (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person)
    PR.ProductReviewID, PR.ProductID, PR.ReviewerName, PR.ReviewDate, PR.EmailAddress, PR.Rating, PR.Comments, PR.ModifiedDate,
    -- ^^ ProductReview (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductReview)
    PD.ProductID, PD.DocumentNode, PD.ModifiedDate,
    -- ^^ ProductDocument (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductDocument)
    D.DocumentNode, D.DocumentLevel, D.Title, D.Owner, D.FolderFlag, D.FileName, D.FileExtension, D.Revision, D.ChangeNumber, D.Status, D.DocumentSummary, D.Document, D.rowguid, D.ModifiedDate,
    -- ^^ Document   (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductDocument -> Document)
    PCH.ProductID, PCH.StartDate, PCH.EndDate, PCH.StandardCost, PCH.ModifiedDate,
    -- ^^ ProductCostHistory (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductCostHistory)
    PLPH.ProductID, PLPH.StartDate, PLPH.EndDate, PLPH.ListPrice, PLPH.ModifiedDate,
    -- ^^ ProductListPriceHistory (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductListPriceHistory)
    PV.ProductID, PV.BusinessEntityID, PV.AverageLeadTime, PV.StandardPrice, PV.LastReceiptCost, PV.LastReceiptDate, PV.MinOrderQty, PV.MaxOrderQty, PV.OnOrderQty, PV.UnitMeasureCode, PV.ModifiedDate,
    -- ^^ ProductVendor (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductVendor)
    V.BusinessEntityID, V.AccountNumber, V.Name, V.CreditRating, V.PreferredVendorStatus, V.ActiveFlag, V.PurchasingWebServiceURL, V.ModifiedDate,
    -- ^^ Vendor     (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductVendor -> Vendor)
    PPP.ProductID, PPP.ProductPhotoID, PPP.[Primary], PPP.ModifiedDate,
    -- ^^ ProductProductPhoto (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductProductPhoto)
    PP.ProductPhotoID, PP.ThumbNailPhoto, PP.ThumbnailPhotoFileName, PP.LargePhoto, PP.LargePhotoFileName, PP.ModifiedDate,
    -- ^^ ProductPhoto (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductProductPhoto -> ProductPhoto)
    PI.ProductID, PI.LocationID, PI.Shelf, PI.Bin, PI.Quantity, PI.rowguid, PI.ModifiedDate,
    -- ^^ ProductInventory (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductInventory)
    L.LocationID, L.Name, L.CostRate, L.Availability, L.ModifiedDate,
    -- ^^ Location   (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductInventory -> Location)
    BOM.BillOfMaterialsID, BOM.ProductAssemblyID, BOM.ComponentID, BOM.StartDate, BOM.EndDate, BOM.UnitMeasureCode, BOM.BOMLevel, BOM.PerAssemblyQty, BOM.ModifiedDate,
    -- ^^ BillOfMaterials (SalesOrderDetail -> SpecialOfferProduct -> Product -> BillOfMaterials)
    POD.PurchaseOrderID, POD.PurchaseOrderDetailID, POD.DueDate, POD.OrderQty, POD.ProductID, POD.UnitPrice, POD.LineTotal, POD.ReceivedQty, POD.RejectedQty, POD.StockedQty, POD.ModifiedDate,
    -- ^^ PurchaseOrderDetail (SalesOrderDetail -> SpecialOfferProduct -> Product -> PurchaseOrderDetail)
    POH.PurchaseOrderID, POH.RevisionNumber, POH.Status, POH.EmployeeID, POH.VendorID, POH.ShipMethodID, POH.OrderDate, POH.ShipDate, POH.SubTotal, POH.TaxAmt, POH.Freight, POH.TotalDue, POH.ModifiedDate,
    -- ^^ PurchaseOrderHeader (SalesOrderDetail -> SpecialOfferProduct -> Product -> PurchaseOrderDetail -> PurchaseOrderHeader)
    WO.WorkOrderID, WO.ProductID, WO.OrderQty, WO.StockedQty, WO.ScrappedQty, WO.StartDate, WO.EndDate, WO.DueDate, WO.ScrapReasonID, WO.ModifiedDate,
    -- ^^ WorkOrder  (SalesOrderDetail -> SpecialOfferProduct -> Product -> WorkOrder)
    SR.ScrapReasonID, SR.Name, SR.ModifiedDate,
    -- ^^ ScrapReason (SalesOrderDetail -> SpecialOfferProduct -> Product -> WorkOrder -> ScrapReason)
    WOR.WorkOrderID, WOR.ProductID, WOR.OperationSequence, WOR.LocationID, WOR.ScheduledStartDate, WOR.ScheduledEndDate, WOR.ActualStartDate, WOR.ActualEndDate, WOR.ActualResourceHrs, WOR.PlannedCost, WOR.ActualCost, WOR.ModifiedDate,
    -- ^^ WorkOrderRouting (SalesOrderDetail -> SpecialOfferProduct -> Product -> WorkOrder -> WorkOrderRouting)
    TH.TransactionID, TH.ProductID, TH.ReferenceOrderID, TH.ReferenceOrderLineID, TH.TransactionDate, TH.TransactionType, TH.Quantity, TH.ActualCost, TH.ModifiedDate,
    -- ^^ TransactionHistory (SalesOrderDetail -> SpecialOfferProduct -> Product -> TransactionHistory)
    SCI.ShoppingCartItemID, SCI.ShoppingCartID, SCI.Quantity, SCI.ProductID, SCI.DateCreated, SCI.ModifiedDate,
    -- ^^ ShoppingCartItem (SalesOrderDetail -> SpecialOfferProduct -> Product -> ShoppingCartItem)
    PMI.ProductModelID, PMI.IllustrationID, PMI.ModifiedDate,
    -- ^^ ProductModelIllustration (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductModel -> ProductModelIllustration)
    I.IllustrationID, I.Diagram, I.ModifiedDate,
    -- ^^ Illustration (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductModel -> ProductModelIllustration -> Illustration)
    PMPDC.ProductModelID, PMPDC.ProductDescriptionID, PMPDC.CultureID, PMPDC.ModifiedDate,
    -- ^^ ProductModelProductDescriptionCulture (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductModel -> ProductModelProductDescriptionCulture)
    CUL.CultureID, CUL.Name, CUL.ModifiedDate,
    -- ^^ Culture    (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductModel -> ProductModelProductDescriptionCulture -> Culture)
    PDR.ProductDescriptionID, PDR.Description, PDR.rowguid, PDR.ModifiedDate,
    -- ^^ ProductDescription (SalesOrderDetail -> SpecialOfferProduct -> Product -> ProductModel -> ProductModelProductDescriptionCulture -> ProductDescription)
    SOHSR.SalesOrderID, SOHSR.SalesReasonID, SOHSR.ModifiedDate,
    -- ^^ SalesOrderHeaderSalesReason (SalesOrderDetail -> SalesOrderHeader -> SalesOrderHeaderSalesReason)
    SRA.SalesReasonID, SRA.Name, SRA.ReasonType, SRA.ModifiedDate,
    -- ^^ SalesReason (SalesOrderDetail -> SalesOrderHeader -> SalesOrderHeaderSalesReason -> SalesReason)
    CRC.CountryRegionCode, CRC.CurrencyCode, CRC.ModifiedDate,
    -- ^^ CountryRegionCurrency (SalesOrderDetail -> SalesOrderHeader -> SalesTerritory -> CountryRegion -> CountryRegionCurrency)
    STH.BusinessEntityID, STH.TerritoryID, STH.StartDate, STH.EndDate, STH.rowguid, STH.ModifiedDate,
    -- ^^ SalesTerritoryHistory (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> SalesTerritoryHistory)
    SPQH.BusinessEntityID, SPQH.QuotaDate, SPQH.SalesQuota, SPQH.rowguid, SPQH.ModifiedDate,
    -- ^^ SalesPersonQuotaHistory (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> SalesPersonQuotaHistory)
    JC.JobCandidateID, JC.BusinessEntityID, JC.Resume, JC.ModifiedDate,
    -- ^^ JobCandidate (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> Employee -> JobCandidate)
    EDH.BusinessEntityID, EDH.DepartmentID, EDH.ShiftID, EDH.StartDate, EDH.EndDate, EDH.ModifiedDate,
    -- ^^ EmployeeDepartmentHistory (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> Employee -> EmployeeDepartmentHistory)
    DE.DepartmentID, DE.Name, DE.GroupName, DE.ModifiedDate,
    -- ^^ Department (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> Employee -> EmployeeDepartmentHistory -> Department)
    SH.ShiftID, SH.Name, SH.StartTime, SH.EndTime, SH.ModifiedDate,
    -- ^^ Shift      (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> Employee -> EmployeeDepartmentHistory -> Shift)
    EPH.BusinessEntityID, EPH.RateChangeDate, EPH.Rate, EPH.PayFrequency, EPH.ModifiedDate,
    -- ^^ EmployeePayHistory (SalesOrderDetail -> SalesOrderHeader -> SalesPerson -> Employee -> EmployeePayHistory)
    BEA.BusinessEntityID, BEA.AddressID, BEA.AddressTypeID, BEA.rowguid, BEA.ModifiedDate,
    -- ^^ BusinessEntityAddress (SalesOrderDetail -> SalesOrderHeader -> Address -> BusinessEntityAddress)
    AT.AddressTypeID, AT.Name, AT.rowguid, AT.ModifiedDate,
    -- ^^ AddressType (SalesOrderDetail -> SalesOrderHeader -> Address -> BusinessEntityAddress -> AddressType)
    STR.SalesTaxRateID, STR.StateProvinceID, STR.TaxType, STR.TaxRate, STR.Name, STR.rowguid, STR.ModifiedDate,
    -- ^^ SalesTaxRate (SalesOrderDetail -> SalesOrderHeader -> Address -> StateProvince -> SalesTaxRate)
    BEC.BusinessEntityID, BEC.PersonID, BEC.ContactTypeID, BEC.rowguid, BEC.ModifiedDate,
    -- ^^ BusinessEntityContact (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person -> BusinessEntityContact)
    CT.ContactTypeID, CT.Name, CT.ModifiedDate,
    -- ^^ ContactType (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person -> BusinessEntityContact -> ContactType)
    PCC.BusinessEntityID, PCC.CreditCardID, PCC.ModifiedDate,
    -- ^^ PersonCreditCard (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person -> PersonCreditCard)
    EA.BusinessEntityID, EA.EmailAddressID, EA.EmailAddress, EA.rowguid, EA.ModifiedDate,
    -- ^^ EmailAddress (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person -> EmailAddress)
    PA.BusinessEntityID, PA.PasswordHash, PA.PasswordSalt, PA.rowguid, PA.ModifiedDate,
    -- ^^ Password   (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person -> Password)
    PPE.BusinessEntityID, PPE.PhoneNumber, PPE.PhoneNumberTypeID, PPE.ModifiedDate,
    -- ^^ PersonPhone (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person -> PersonPhone)
    PNT.PhoneNumberTypeID, PNT.Name, PNT.ModifiedDate
    -- ^^ PhoneNumberType (SalesOrderDetail -> SalesOrderHeader -> Customer -> Person -> PersonPhone -> PhoneNumberType)
FROM Sales.SalesOrderDetail SOD
	LEFT JOIN Sales.SpecialOfferProduct SOP ON SOP.ProductID = SOD.ProductID AND SOP.SpecialOfferID = SOD.SpecialOfferID
	LEFT JOIN Sales.SpecialOffer SO ON SO.SpecialOfferID = SOP.SpecialOfferID
	LEFT JOIN Production.Product P ON P.ProductID = SOP.ProductID
	LEFT JOIN Production.ProductSubcategory PS ON PS.ProductSubcategoryID = P.ProductSubcategoryID
	LEFT JOIN Production.ProductCategory PC ON PC.ProductCategoryID = PS.ProductCategoryID
	LEFT JOIN Production.UnitMeasure UM ON UM.UnitMeasureCode = P.SizeUnitMeasureCode
	LEFT JOIN Production.ProductModel PM ON PM.ProductModelID = P.ProductModelID
	LEFT JOIN Sales.SalesOrderHeader SOH ON SOH.SalesOrderID = SOD.SalesOrderID
	LEFT JOIN Purchasing.ShipMethod SM ON SM.ShipMethodID = SOH.ShipMethodID
	LEFT JOIN Sales.SalesTerritory ST ON ST.TerritoryID = SOH.TerritoryID
	LEFT JOIN Person.CountryRegion CR ON CR.CountryRegionCode = ST.CountryRegionCode
	LEFT JOIN Sales.SalesPerson SP ON SP.BusinessEntityID = SOH.SalesPersonID
	LEFT JOIN HumanResources.Employee E ON E.BusinessEntityID = SP.BusinessEntityID
	LEFT JOIN Sales.CurrencyRate CRU ON CRU.CurrencyRateID = SOH.CurrencyRateID
	LEFT JOIN Sales.Currency C ON C.CurrencyCode = CRU.FromCurrencyCode
	LEFT JOIN Sales.CreditCard CC ON CC.CreditCardID = SOH.CreditCardID
	LEFT JOIN Person.Address A ON A.AddressID = SOH.BillToAddressID
	LEFT JOIN Person.StateProvince SPT ON SPT.StateProvinceID = A.StateProvinceID
	LEFT JOIN Sales.Customer CU ON CU.CustomerID = SOH.CustomerID
	LEFT JOIN Sales.Store S ON S.BusinessEntityID = CU.StoreID
	LEFT JOIN Person.BusinessEntity BE ON BE.BusinessEntityID = S.BusinessEntityID
	LEFT JOIN Person.Person PE ON PE.BusinessEntityID = CU.PersonID
	LEFT JOIN Production.ProductReview PR ON PR.ProductID = P.ProductID
	LEFT JOIN Production.ProductDocument PD ON PD.ProductID = P.ProductID
	LEFT JOIN Production.Document D ON D.DocumentNode = PD.DocumentNode
	LEFT JOIN Production.ProductCostHistory PCH ON PCH.ProductID = P.ProductID
	LEFT JOIN Production.ProductListPriceHistory PLPH ON PLPH.ProductID = P.ProductID
	LEFT JOIN Purchasing.ProductVendor PV ON PV.ProductID = P.ProductID
	LEFT JOIN Purchasing.Vendor V ON V.BusinessEntityID = PV.BusinessEntityID
	LEFT JOIN Production.ProductProductPhoto PPP ON PPP.ProductID = P.ProductID
	LEFT JOIN Production.ProductPhoto PP ON PP.ProductPhotoID = PPP.ProductPhotoID
	LEFT JOIN Production.ProductInventory PI ON PI.ProductID = P.ProductID
	LEFT JOIN Production.Location L ON L.LocationID = PI.LocationID
	LEFT JOIN Production.BillOfMaterials BOM ON BOM.ProductAssemblyID = P.ProductID
	LEFT JOIN Purchasing.PurchaseOrderDetail POD ON POD.ProductID = P.ProductID
	LEFT JOIN Purchasing.PurchaseOrderHeader POH ON POH.PurchaseOrderID = POD.PurchaseOrderID
	LEFT JOIN Production.WorkOrder WO ON WO.ProductID = P.ProductID
	LEFT JOIN Production.ScrapReason SR ON SR.ScrapReasonID = WO.ScrapReasonID
	LEFT JOIN Production.WorkOrderRouting WOR ON WOR.WorkOrderID = WO.WorkOrderID
	LEFT JOIN Production.TransactionHistory TH ON TH.ProductID = P.ProductID
	LEFT JOIN Sales.ShoppingCartItem SCI ON SCI.ProductID = P.ProductID
	LEFT JOIN Production.ProductModelIllustration PMI ON PMI.ProductModelID = PM.ProductModelID
	LEFT JOIN Production.Illustration I ON I.IllustrationID = PMI.IllustrationID
	LEFT JOIN Production.ProductModelProductDescriptionCulture PMPDC ON PMPDC.ProductModelID = PM.ProductModelID
	LEFT JOIN Production.Culture CUL ON CUL.CultureID = PMPDC.CultureID
	LEFT JOIN Production.ProductDescription PDR ON PDR.ProductDescriptionID = PMPDC.ProductDescriptionID
	LEFT JOIN Sales.SalesOrderHeaderSalesReason SOHSR ON SOHSR.SalesOrderID = SOH.SalesOrderID
	LEFT JOIN Sales.SalesReason SRA ON SRA.SalesReasonID = SOHSR.SalesReasonID
	LEFT JOIN Sales.CountryRegionCurrency CRC ON CRC.CountryRegionCode = CR.CountryRegionCode
	LEFT JOIN Sales.SalesTerritoryHistory STH ON STH.BusinessEntityID = SP.BusinessEntityID
	LEFT JOIN Sales.SalesPersonQuotaHistory SPQH ON SPQH.BusinessEntityID = SP.BusinessEntityID
	LEFT JOIN HumanResources.JobCandidate JC ON JC.BusinessEntityID = E.BusinessEntityID
	LEFT JOIN HumanResources.EmployeeDepartmentHistory EDH ON EDH.BusinessEntityID = E.BusinessEntityID
	LEFT JOIN HumanResources.Department DE ON DE.DepartmentID = EDH.DepartmentID
	LEFT JOIN HumanResources.Shift SH ON SH.ShiftID = EDH.ShiftID
	LEFT JOIN HumanResources.EmployeePayHistory EPH ON EPH.BusinessEntityID = E.BusinessEntityID
	LEFT JOIN Person.BusinessEntityAddress BEA ON BEA.AddressID = A.AddressID
	LEFT JOIN Person.AddressType AT ON AT.AddressTypeID = BEA.AddressTypeID
	LEFT JOIN Sales.SalesTaxRate STR ON STR.StateProvinceID = SPT.StateProvinceID
	LEFT JOIN Person.BusinessEntityContact BEC ON BEC.PersonID = PE.BusinessEntityID
	LEFT JOIN Person.ContactType CT ON CT.ContactTypeID = BEC.ContactTypeID
	LEFT JOIN Sales.PersonCreditCard PCC ON PCC.BusinessEntityID = PE.BusinessEntityID
	LEFT JOIN Person.EmailAddress EA ON EA.BusinessEntityID = PE.BusinessEntityID
	LEFT JOIN Person.Password PA ON PA.BusinessEntityID = PE.BusinessEntityID
	LEFT JOIN Person.PersonPhone PPE ON PPE.BusinessEntityID = PE.BusinessEntityID
	LEFT JOIN Person.PhoneNumberType PNT ON PNT.PhoneNumberTypeID = PPE.PhoneNumberTypeID
";
    }
}
