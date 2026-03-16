-- Índices recomendados para mejorar filtros y agrupaciones
-- Ejecutar en la base de datos (MySQL/MariaDB)

CREATE INDEX IF NOT EXISTS IX_Facturas_Fecha ON Facturas(Fecha);
CREATE INDEX IF NOT EXISTS IX_Facturas_ClienteId ON Facturas(ClienteId);

CREATE INDEX IF NOT EXISTS IX_FacturaDetalles_ProductoId ON FacturaDetalles(ProductoId);

CREATE INDEX IF NOT EXISTS IX_MovimientosInventario_Fecha ON MovimientosInventario(Fecha);
CREATE INDEX IF NOT EXISTS IX_MovimientosInventario_ProductoId ON MovimientosInventario(ProductoId);

CREATE INDEX IF NOT EXISTS IX_Productos_CategoriaId ON Productos(CategoriaId);
CREATE INDEX IF NOT EXISTS IX_Productos_MarcaId ON Productos(MarcaId);

-- Ajustar nombres según convenga al esquema real.
