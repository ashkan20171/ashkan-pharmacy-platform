/* Phase 10 has no new relational entities. This marker script is intentionally
   safe to run after Phase 9. The BFF session is an HttpOnly browser cookie and
   is not persisted in SQL Server. */
SET NOCOUNT ON;
PRINT 'Ashkan Pharmacy Phase 10: no database schema changes required.';
GO
