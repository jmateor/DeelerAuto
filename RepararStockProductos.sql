USE FacturaproDB;
GO

-- Reparar productos sin registro en StocksAlmacen
INSERT INTO StocksAlmacen (ProductoId, AlmacenId, Cantidad, UltimaActualizacion)
SELECT
    p.Id,
    (SELECT TOP 1 Id FROM Almacenes WHERE EsPrincipalAlmacen = 1 AND Activo = 1),
    p.Stock,
    GETDATE()
FROM Productos p
WHERE p.Activo = 1
  AND p.ControlaStock = 1
  AND NOT EXISTS (
      SELECT 1 FROM StocksAlmacen sa
      WHERE sa.ProductoId = p.Id
        AND sa.AlmacenId = (SELECT TOP 1 Id FROM Almacenes WHERE EsPrincipalAlmacen = 1 AND Activo = 1)
  );

-- Verificar resultado
SELECT 'Productos reparados' as Metrica, COUNT(*) as Cantidad
FROM StocksAlmacen sa
INNER JOIN Productos p ON sa.ProductoId = p.Id
WHERE p.Activo = 1 AND sa.Cantidad > 0;

SELECT p.Id, p.Codigo, p.Nombre, sa.Cantidad as StockEnAlmacen
FROM Productos p
LEFT JOIN StocksAlmacen sa ON sa.ProductoId = p.Id
WHERE p.Activo = 1
ORDER BY p.Nombre;
GO
