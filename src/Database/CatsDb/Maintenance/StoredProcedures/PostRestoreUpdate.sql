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

    -- Restore access to users in 'developer' group.
    DECLARE @Sql NVARCHAR(MAX);

    SELECT @Sql = STRING_AGG(
        CAST(
            CASE
                WHEN DATABASE_PRINCIPAL_ID(p.name) IS NULL
                THEN N'CREATE USER ' + QUOTENAME(p.name)
                    + N' FOR LOGIN ' + QUOTENAME(p.name) + N';'
                ELSE N'ALTER USER ' + QUOTENAME(p.name)
                    + N' WITH LOGIN = ' + QUOTENAME(p.name) + N';'
            END
            + CASE
                WHEN IS_ROLEMEMBER('db_owner', p.name) = 1
                THEN N''
                ELSE N'ALTER ROLE [db_owner] ADD MEMBER '
                    + QUOTENAME(p.name) + N';'
            END
        AS NVARCHAR(MAX)), CHAR(10))
    FROM sys.server_role_members AS rm
    JOIN sys.server_principals AS p
        ON p.principal_id = rm.member_principal_id
    JOIN sys.server_principals AS r
        ON r.principal_id = rm.role_principal_id
    WHERE r.name = 'developer'
        AND p.type = 'S'
        AND p.is_disabled = 0;

    IF @Sql IS NOT NULL
        EXEC sys.sp_executesql @Sql;
END
