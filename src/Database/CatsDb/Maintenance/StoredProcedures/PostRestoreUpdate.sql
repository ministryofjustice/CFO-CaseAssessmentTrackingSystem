CREATE PROCEDURE [Maintenance].[PostRestoreUpdate]
AS
BEGIN
    SET NOCOUNT ON;

    -- Run after restoring a production backup into a non-prod environment.
    -- Locks out every user outside the tenants that should stay usable. Must be idempotent.
    UPDATE [Identity].[User]
    SET [LockoutEnd] = '9999-12-31 23:59:59.9999999 +00:00',
        [LockoutEnabled] = 1
    WHERE [TenantId] NOT IN ('1.', '1.1.');
END
