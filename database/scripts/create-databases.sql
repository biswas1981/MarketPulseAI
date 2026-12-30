-- SQL Server Developer Edition (local)
IF DB_ID(N'MarketPulseAI') IS NULL
BEGIN
    CREATE DATABASE MarketPulseAI;
END

IF DB_ID(N'MarketPulseAI_Tests') IS NULL
BEGIN
    CREATE DATABASE MarketPulseAI_Tests;
END
GO