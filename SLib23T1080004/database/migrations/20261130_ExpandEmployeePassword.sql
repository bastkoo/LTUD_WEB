-- PBKDF2$600000$<salt>$<hash> requires 82 characters.
-- Widen the existing column without changing employee passwords.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.Employees') AND name = N'Password'
          AND TYPE_NAME(user_type_id) = N'nvarchar' AND is_nullable = 1
    )
        THROW 50001, 'Expected dbo.Employees.Password to be nullable nvarchar.', 1;

    IF EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.Employees') AND name = N'Password'
          AND max_length > 0 AND max_length < 510
    )
        ALTER TABLE dbo.Employees ALTER COLUMN Password nvarchar(255) NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
