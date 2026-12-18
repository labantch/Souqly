RESTORE FILELISTONLY FROM DISK = N'D:\New folder\Desktop\New folder\Souqly_Backup.bak';
USE master;
GO

DECLARE @dataPath nvarchar(500) = CONVERT(nvarchar(500), SERVERPROPERTY('InstanceDefaultDataPath'));
DECLARE @logPath  nvarchar(500) = CONVERT(nvarchar(500), SERVERPROPERTY('InstanceDefaultLogPath'));

DECLARE @sql nvarchar(max) = N'
RESTORE DATABASE SouqlyDb
FROM DISK = N''D:\New folder\Desktop\New folder\Souqly_Backup.bak''
WITH MOVE ''SouqlyDb'' TO N''' + @dataPath + N'SouqlyDb.mdf'',
     MOVE ''SouqlyDb_log'' TO N''' + @logPath + N'SouqlyDb_log.ldf'',
     REPLACE;';

EXEC sp_executesql @sql;