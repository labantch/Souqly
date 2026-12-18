RESTORE DATABASE Souqly_Restored
FROM DISK = 'D:\New folder\Desktop\New folder\Souqly_Backup.bak'
WITH
    MOVE 'SouqlyDb' TO 'C:\Users\LOGO\Souqly_Restored.mdf',
    MOVE 'SouqlyDb_log' TO 'C:\Users\LOGO\Souqly_Restored_log.ldf',
    REPLACE;
