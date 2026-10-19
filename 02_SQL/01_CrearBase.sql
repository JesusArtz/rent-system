-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/01_CrearBase.sql
-- DESCRIPCIÓN: Script de creación limpia e idempotente de la base de datos
--              MachineryRentalDB y configuración de opciones de concurrencia y motor.
-- AUTOR: Subagente 1A (DBA & Schema Architect) - Integrante 1
-- FECHA: Octubre 2026
-- ============================================================================

USE master;
GO

-- 1. Desconectar sesiones activas y eliminar la base de datos si ya existe
IF DB_ID(N'MachineryRentalDB') IS NOT NULL
BEGIN
    PRINT N'Cerrando conexiones activas y eliminando base de datos MachineryRentalDB existente...';
    ALTER DATABASE [MachineryRentalDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [MachineryRentalDB];
END
GO

-- 2. Crear base de datos MachineryRentalDB limpia
PRINT N'Creando base de datos MachineryRentalDB...';
CREATE DATABASE [MachineryRentalDB];
GO

-- 3. Configurar opciones del motor de base de datos
PRINT N'Configurando opciones de recuperación y comprobación de páginas...';
ALTER DATABASE [MachineryRentalDB] SET RECOVERY SIMPLE;
GO

ALTER DATABASE [MachineryRentalDB] SET PAGE_VERIFY CHECKSUM;
GO

-- 4. Habilitar concurrencia optimista (Snapshot Isolation)
PRINT N'Habilitando READ_COMMITTED_SNAPSHOT y ALLOW_SNAPSHOT_ISOLATION...';
ALTER DATABASE [MachineryRentalDB] SET READ_COMMITTED_SNAPSHOT ON;
GO

ALTER DATABASE [MachineryRentalDB] SET ALLOW_SNAPSHOT_ISOLATION ON;
GO

-- 5. Cambiar el contexto a MachineryRentalDB
USE [MachineryRentalDB];
GO

PRINT N'Base de datos MachineryRentalDB creada y configurada exitosamente.';
GO
