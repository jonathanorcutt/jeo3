using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.VisualBasic;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace JEO3.Monitor.Services
{
    public class SqlScaffoldingTestQueries
    {
        #region Instruction Matrix
        // Procedure execution matrix
        //  Scenario                    Session 1               Session 2	                Session 3	                Session 4
        //  Two-party                   DL_TwoParty_A           DL_TwoParty_B	            —	                        —
        //  Three-party                 DL_ThreeParty_A         DL_ThreeParty_B             DL_ThreeParty_C	            —
        //  Four-party                  DL_FourParty_A          DL_FourParty_B              DL_FourParty_C              DL_FourParty_D
        //  Lock conversion             DL_LockConversion_A     DL_LockConversion_B	        —	                        —
        //  Multi-table                 DL_MultiTable_A         DL_MultiTable_B	            —	                        —
        //  Crowded                     DL_Crowded_A            DL_Crowded_B                DL_Crowded_Waiter(repeat)   —
        //  One-to-many                 BL_OneToMany_Blocker    BL_OneToMany_Waiter(repeat)	—	                        —
        //  Blocking chain              BL_Chain_A              BL_Chain_B                  BL_Chain_C	                —
        #endregion

        #region Deadlocks

        public const string DeadlockTestSchemaName = @"Test";

        #region Creation
        public const string CreateDeadlockObjectsQuery = @"

IF SCHEMA_ID(N'Test') IS NULL
    EXEC(N'CREATE SCHEMA Test');

/* ==========================================
   ACCOUNTS
   ========================================== */

IF OBJECT_ID(N'Test.Accounts', N'U') IS NULL
BEGIN
    CREATE TABLE Test.Accounts
    (
        AccountId   INT NOT NULL,
        AccountName VARCHAR(100) NOT NULL,
        Balance     DECIMAL(18,2) NOT NULL
            CONSTRAINT DF_MT_Accounts_Balance DEFAULT (0),

        CONSTRAINT PK_MT_Accounts
            PRIMARY KEY CLUSTERED (AccountId)
    );
END

/* ==========================================
   ACCOUNT LEDGER
   ========================================== */

IF OBJECT_ID(N'Test.AccountLedger', N'U') IS NULL
BEGIN
    CREATE TABLE Test.AccountLedger
    (
        LedgerId    INT NOT NULL,
        AccountId   INT NOT NULL,
        Amount      DECIMAL(18,2) NOT NULL,
        CreatedAt   DATETIME2 NOT NULL
            CONSTRAINT DF_MT_Ledger_Created
            DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_MT_AccountLedger
            PRIMARY KEY CLUSTERED (LedgerId),

        CONSTRAINT FK_MT_Ledger_Accounts
            FOREIGN KEY (AccountId)
            REFERENCES Test.Accounts(AccountId)
    );
END

/* ==========================================
   INVENTORY
   ========================================== */

IF OBJECT_ID(N'Test.Inventory', N'U') IS NULL
BEGIN
    CREATE TABLE Test.Inventory
    (
        InventoryId INT NOT NULL,
        ProductName VARCHAR(100) NOT NULL,
        Quantity    INT NOT NULL,

        CONSTRAINT PK_MT_Inventory
            PRIMARY KEY CLUSTERED (InventoryId)
    );
END

/* ==========================================
   ORDERS
   ========================================== */

IF OBJECT_ID(N'Test.Orders', N'U') IS NULL
BEGIN
    CREATE TABLE Test.Orders
    (
        OrderId     INT NOT NULL,
        AccountId   INT NOT NULL,
        OrderStatus VARCHAR(30) NOT NULL,

        CONSTRAINT PK_MT_Orders
            PRIMARY KEY CLUSTERED (OrderId),

        CONSTRAINT FK_MT_Orders_Accounts
            FOREIGN KEY (AccountId)
            REFERENCES Test.Accounts(AccountId)
    );
END

/* ==========================================
   ORDER DETAILS
   ========================================== */

IF OBJECT_ID(N'Test.OrderDetails', N'U') IS NULL
BEGIN
    CREATE TABLE Test.OrderDetails
    (
        OrderId     INT NOT NULL,
        LineNumber  INT NOT NULL,
        InventoryId INT NOT NULL,
        Quantity    INT NOT NULL,

        CONSTRAINT PK_MT_OrderDetails
            PRIMARY KEY CLUSTERED (OrderId, LineNumber),

        CONSTRAINT FK_MT_Details_Orders
            FOREIGN KEY (OrderId)
            REFERENCES Test.Orders(OrderId),

        CONSTRAINT FK_MT_Details_Inventory
            FOREIGN KEY (InventoryId)
            REFERENCES Test.Inventory(InventoryId)
    );
END

/* ==========================================
   GENERIC LOCK RESOURCES
   ========================================== */

IF OBJECT_ID(N'Test.Resources', N'U') IS NULL
BEGIN
    CREATE TABLE Test.Resources
    (
        ResourceId INT NOT NULL,
        ResourceName VARCHAR(100) NOT NULL,
        ResourceValue INT NOT NULL
            CONSTRAINT DF_MT_Resources_Value DEFAULT (0),

        CONSTRAINT PK_MT_Resources
            PRIMARY KEY CLUSTERED (ResourceId)
    );
END

/* ==========================================
   ADDITIONAL INDEXES
   ========================================== */

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'Test.AccountLedger')
      AND name = N'IX_MT_Ledger_AccountId'
)
    CREATE NONCLUSTERED INDEX IX_MT_Ledger_AccountId
        ON Test.AccountLedger(AccountId);

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'Test.Orders')
      AND name = N'IX_MT_Orders_AccountId'
)
    CREATE NONCLUSTERED INDEX IX_MT_Orders_AccountId
        ON Test.Orders(AccountId);

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'Test.OrderDetails')
      AND name = N'IX_MT_Details_InventoryId'
)
    CREATE NONCLUSTERED INDEX IX_MT_Details_InventoryId
        ON Test.OrderDetails(InventoryId);
";
        #endregion

        #region Seeding
        public const string DeadlockSeedQuery = @"

IF NOT EXISTS (SELECT 1 FROM Test.Accounts WHERE AccountId = 1)
    INSERT Test.Accounts (AccountId, AccountName, Balance)
    VALUES (1, 'Test Account 1', 1000);

IF NOT EXISTS (SELECT 1 FROM Test.Accounts WHERE AccountId = 2)
    INSERT Test.Accounts (AccountId, AccountName, Balance)
    VALUES (2, 'Test Account 2', 2000);

IF NOT EXISTS (SELECT 1 FROM Test.Accounts WHERE AccountId = 3)
    INSERT Test.Accounts (AccountId, AccountName, Balance)
    VALUES (3, 'Test Account 3', 3000);

IF NOT EXISTS (SELECT 1 FROM Test.Accounts WHERE AccountId = 4)
    INSERT Test.Accounts (AccountId, AccountName, Balance)
    VALUES (4, 'Test Account 4', 4000);

IF NOT EXISTS (SELECT 1 FROM Test.AccountLedger WHERE LedgerId = 1)
    INSERT Test.AccountLedger (LedgerId, AccountId, Amount)
    VALUES (1, 1, 100);

IF NOT EXISTS (SELECT 1 FROM Test.Inventory WHERE InventoryId = 1)
    INSERT Test.Inventory (InventoryId, ProductName, Quantity)
    VALUES (1, 'Test Product 1', 100);

IF NOT EXISTS (SELECT 1 FROM Test.Inventory WHERE InventoryId = 2)
    INSERT Test.Inventory (InventoryId, ProductName, Quantity)
    VALUES (2, 'Test Product 2', 200);

IF NOT EXISTS (SELECT 1 FROM Test.Orders WHERE OrderId = 1)
    INSERT Test.Orders (OrderId, AccountId, OrderStatus)
    VALUES (1, 1, 'Test');

IF NOT EXISTS (SELECT 1 FROM Test.OrderDetails WHERE OrderId = 1 AND LineNumber = 1)
    INSERT Test.OrderDetails (OrderId, LineNumber, InventoryId, Quantity)
    VALUES (1, 1, 1, 5);

INSERT Test.Resources (ResourceId, ResourceName)
SELECT V.ResourceId, V.ResourceName
FROM (VALUES
    (1, 'Resource A'),
    (2, 'Resource B'),
    (3, 'Resource C'),
    (4, 'Resource D'),
    (5, 'Resource E'),
    (6, 'Resource F'),
    (7, 'Resource G'),
    (8, 'Resource H')
) V(ResourceId, ResourceName)
WHERE NOT EXISTS
(
    SELECT 1
    FROM Test.Resources R
    WHERE R.ResourceId = V.ResourceId
);
";
        #endregion

        #region Procedures

        #region Two Party
        public const string CreateDeadlockProceduresTwoPartyAQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_TwoParty_A
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 1;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 2;

        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        PRINT CONCAT('DL_TwoParty_A: ', ERROR_MESSAGE());
    END CATCH
END
";
        public const string CreateDeadlockProceduresTwoPartyBQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_TwoParty_B
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 2;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 1;

        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;

        PRINT CONCAT('DL_TwoParty_B: ', ERROR_MESSAGE());
    END CATCH
END
";
        #endregion

        #region Three Party
        public const string CreateDeadlockProceduresThreePartyAQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_ThreeParty_A
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 1;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 2;

        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        PRINT CONCAT('DL_ThreeParty_A: ', ERROR_MESSAGE());
    END CATCH
END";
        public const string CreateDeadlockProceduresThreePartyBQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_ThreeParty_B
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 2;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 3;

        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        PRINT CONCAT('DL_ThreeParty_B: ', ERROR_MESSAGE());
    END CATCH
END";
        public const string CreateDeadlockProceduresThreePartyCQuery = @"

CREATE OR ALTER PROCEDURE Test.DL_ThreeParty_C
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 3;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Resources
        SET ResourceValue = ResourceValue + 1
        WHERE ResourceId = 1;

        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        PRINT CONCAT('DL_ThreeParty_C: ', ERROR_MESSAGE());
    END CATCH
END
";
        #endregion

        #region Four Party
        public const string CreateDeadlockProceduresFourPartyAQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_FourParty_A
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 1;
        WAITFOR DELAY '00:00:05';
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 2;
        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        public const string CreateDeadlockProceduresFourPartyBQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_FourParty_B
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 2;
        WAITFOR DELAY '00:00:05';
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 3;
        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        public const string CreateDeadlockProceduresFourPartyCQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_FourParty_C
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 3;
        WAITFOR DELAY '00:00:05';
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 4;
        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        public const string CreateDeadlockProceduresFourPartyDQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_FourParty_D
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 4;
        WAITFOR DELAY '00:00:05';
        UPDATE Test.Resources SET ResourceValue += 1 WHERE ResourceId = 1;
        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END
";
        #endregion

        #region Conversion
        public const string CreateDeadlockProceduresConversionAQuery = @"
CREATE OR ALTER PROCEDURE Test.DL_LockConversion_A
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;
        BEGIN TRANSACTION;

        DECLARE @Balance DECIMAL(18,2);

        SELECT @Balance = Balance
        FROM Test.Accounts WITH (HOLDLOCK)
        WHERE AccountId = 1;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Accounts
        SET Balance = Balance + 1
        WHERE AccountId = 1;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT CONCAT('DL_LockConversion_A: ', ERROR_MESSAGE());
    END CATCH

    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
END";
        public const string CreateDeadlockProceduresConversionBQuery = @"

CREATE OR ALTER PROCEDURE Test.DL_LockConversion_B
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;
        BEGIN TRANSACTION;

        DECLARE @Balance DECIMAL(18,2);

        SELECT @Balance = Balance
        FROM Test.Accounts WITH (HOLDLOCK)
        WHERE AccountId = 1;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Accounts
        SET Balance = Balance + 1
        WHERE AccountId = 1;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT CONCAT('DL_LockConversion_B: ', ERROR_MESSAGE());
    END CATCH

    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
END
";
        #endregion

        #region Multi Table
        public const string CreadeDeadlockProceduresMultiTableAQuery = @"

CREATE OR ALTER PROCEDURE Test.DL_MultiTable_A
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Accounts
        SET Balance = Balance + 1
        WHERE AccountId = 1;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.AccountLedger
        SET Amount = Amount + 1
        WHERE LedgerId = 1;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT CONCAT('DL_MultiTable_A: ', ERROR_MESSAGE());
    END CATCH
END";
        public const string CreadeDeadlockProceduresMultiTableBQuery = @"

CREATE OR ALTER PROCEDURE Test.DL_MultiTable_B
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.AccountLedger
        SET Amount = Amount + 1
        WHERE LedgerId = 1;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Accounts
        SET Balance = Balance + 1
        WHERE AccountId = 1;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT CONCAT('DL_MultiTable_B: ', ERROR_MESSAGE());
    END CATCH
END
";
        #endregion

        #region Crowded
        public const string CreateDeadlockProceduresCrowdedAQuery = @"

CREATE OR ALTER PROCEDURE Test.DL_Crowded_A
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;
    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 1;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 2;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        public const string CreateDeadlockProceduresCrowdedBQuery = @"

CREATE OR ALTER PROCEDURE Test.DL_Crowded_B
AS
BEGIN
    SET NOCOUNT ON;
    SET DEADLOCK_PRIORITY LOW;
    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 2;

        WAITFOR DELAY '00:00:05';

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 1;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END
";
        public const string CreateDeadlockProceduresCrowdedWaiterQuery = @"

CREATE OR ALTER PROCEDURE Test.DL_Crowded_Waiter
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 1;

        WAITFOR DELAY '00:00:02';

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        #endregion

        #region Blocking 
        public const string CreateDeadlockProceduresBlockingBlockerQuery = @"
CREATE OR ALTER PROCEDURE Test.BL_OneToMany_Blocker
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 1;

        -- Hold the lock long enough for waiters to accumulate.
        WAITFOR DELAY '00:00:30';

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END
";
        public const string CreateDeadlockProceduresBlockingWaiterQuery = @"

CREATE OR ALTER PROCEDURE Test.BL_OneToMany_Waiter
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 1;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        #endregion

        #region Cascading Blocking
        public const string CreateDeadlockProceduresCascadingBlockingAQuery = @"
CREATE OR ALTER PROCEDURE Test.BL_Chain_A
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 1;

        WAITFOR DELAY '00:00:30';

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        public const string CreateDeadlockProceduresCascadingBlockingBQuery = @"

CREATE OR ALTER PROCEDURE Test.BL_Chain_B
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 2;

        WAITFOR DELAY '00:00:02';

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 1;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END";
        public const string CreateDeadlockProceduresCascadingBlockingCQuery = @"

CREATE OR ALTER PROCEDURE Test.BL_Chain_C
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE Test.Resources
        SET ResourceValue += 1
        WHERE ResourceId = 2;

        ROLLBACK;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        PRINT ERROR_MESSAGE();
    END CATCH
END
";
        #endregion

        #endregion

        #endregion
    }
}
