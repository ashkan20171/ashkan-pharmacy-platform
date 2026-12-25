/*
  Run only after AshkanPharmacy has been provisioned with the reviewed schema.
  Replace the sqlcmd variables with a strong, independently generated app credential.
*/
:setvar AppLogin "ashkan_app"
:setvar AppPassword "REPLACE_WITH_A_STRONG_PASSWORD"
USE [master];
GO
IF DB_ID(N'AshkanPharmacy') IS NULL
    THROW 51000, 'AshkanPharmacy database must be provisioned from reviewed migrations before app login setup.', 1;
GO
IF N'$(AppPassword)' = N'REPLACE_WITH_A_STRONG_PASSWORD'
    THROW 51001, 'Replace AppPassword before running this script.', 1;
GO
IF NOT EXISTS (SELECT 1 FROM sys.sql_logins WHERE name = N'$(AppLogin)')
BEGIN
    DECLARE @password nvarchar(256) = N'$(AppPassword)';
    DECLARE @sql nvarchar(max) =
        N'CREATE LOGIN ' + QUOTENAME(N'$(AppLogin)') +
        N' WITH PASSWORD = ' + QUOTENAME(@password, '''') +
        N', CHECK_POLICY = ON, CHECK_EXPIRATION = ON;';
    EXEC(@sql);
END;
GO
USE [AshkanPharmacy];
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$(AppLogin)')
    EXEC(N'CREATE USER ' + QUOTENAME(N'$(AppLogin)') + N' FOR LOGIN ' + QUOTENAME(N'$(AppLogin)') + N';');
GO
IF NOT EXISTS (
    SELECT 1 FROM sys.database_role_members drm
    JOIN sys.database_principals r ON r.principal_id = drm.role_principal_id
    JOIN sys.database_principals m ON m.principal_id = drm.member_principal_id
    WHERE r.name = N'db_datareader' AND m.name = N'$(AppLogin)')
    ALTER ROLE [db_datareader] ADD MEMBER [$(AppLogin)];
IF NOT EXISTS (
    SELECT 1 FROM sys.database_role_members drm
    JOIN sys.database_principals r ON r.principal_id = drm.role_principal_id
    JOIN sys.database_principals m ON m.principal_id = drm.member_principal_id
    WHERE r.name = N'db_datawriter' AND m.name = N'$(AppLogin)')
    ALTER ROLE [db_datawriter] ADD MEMBER [$(AppLogin)];
GO
