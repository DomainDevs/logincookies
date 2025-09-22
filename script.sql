/*
CREATE TABLE RefreshTokens (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    Token TEXT NOT NULL,
    TokenType TEXT NOT NULL,        -- 'Access' o 'Refresh'
    JwtToken TEXT,                  -- opcional
    ExpiryDate DATETIME NOT NULL,
    MaxExpiryDate DATETIME NOT NULL,
    Revoked INTEGER NOT NULL DEFAULT 0,  -- 0 = false, 1 = true
    CreatedAt DATETIME NOT NULL DEFAULT (datetime('now'))
);

-- Índices para búsquedas rápidas
CREATE INDEX idx_RefreshTokens_Token ON RefreshTokens(Token);
CREATE INDEX idx_RefreshTokens_UserId ON RefreshTokens(UserId);
CREATE INDEX idx_RefreshTokens_UserId_TokenType ON RefreshTokens(UserId, TokenType);
*/

-----------------------------------------------------------------------------------------
/*
CREATE TABLE RefreshTokens (
    Token TEXT PRIMARY KEY,
    UserId INTEGER NOT NULL,
    TokenType TEXT NOT NULL,
    AccessToken TEXT NOT NULL,
    ExpiryDate DATETIME NOT NULL,
    MaxExpiryDate DATETIME NOT NULL,
    Revoked INTEGER DEFAULT 0,
    CreatedAt DATETIME NOT NULL,
    DeviceId TEXT
);
*/

-----------------------------------------------------------------------------------------
CREATE TABLE RefreshTokens (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    Token TEXT NOT NULL UNIQUE,           -- Refresh token
    TokenType TEXT NOT NULL,              -- Siempre 'Refresh'
    AccessToken TEXT NOT NULL,            -- JWT generado por este refresh token
    ExpiryDate DATETIME NOT NULL,         -- Corta expiración del refresh
    MaxExpiryDate DATETIME NOT NULL,      -- Expiración máxima
    Revoked INTEGER NOT NULL DEFAULT 0,   -- 0=false, 1=true
    CreatedAt DATETIME NOT NULL DEFAULT (datetime('now')),
    DeviceId TEXT NOT NULL                -- Identifica el dispositivo
);

-- Índices para mejorar rendimiento de consultas
CREATE INDEX idx_RefreshTokens_User_Device ON RefreshTokens(UserId, DeviceId);
CREATE INDEX idx_RefreshTokens_AccessToken ON RefreshTokens(AccessToken);
CREATE INDEX idx_RefreshTokens_UserId_TokenType ON RefreshTokens(UserId, TokenType);

-----------------------------------------------------------------------------------------
--Tabla de revokados
-- Tabla RevokedRefreshTokens actualizada
CREATE TABLE RevokedRefreshTokens (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    Token TEXT NOT NULL UNIQUE,           -- Refresh token revocado
    AccessToken TEXT NOT NULL,            -- JWT asociado al refresh token
	DeviceId TEXT NOT NULL DEFAULT '',
    RevokedAt DATETIME NOT NULL DEFAULT (datetime('now')),  -- cuándo fue revocado
    ExpiryDate DATETIME NOT NULL,         -- expiración original del refresh
    MaxExpiryDate DATETIME NOT NULL,      -- expiración máxima
    Reason TEXT,                          -- opcional, motivo de revocación
    CreatedAt DATETIME NOT NULL DEFAULT (datetime('now'))
);

-- Índices recomendados
CREATE INDEX idx_RevokedTokens_Token ON RevokedRefreshTokens(Token);
CREATE INDEX idx_RevokedTokens_User_Device ON RevokedRefreshTokens(UserId, DeviceId);

-----------------------------------------------------------------------------------------
CREATE TABLE UserDevices (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    DeviceId TEXT NOT NULL,
    LastUsedAt DATETIME NOT NULL DEFAULT (datetime('now')),
    CreatedAt DATETIME NOT NULL DEFAULT (datetime('now')),
    UNIQUE(UserId, DeviceId)
);

CREATE INDEX idx_UserDevices_UserId ON UserDevices(UserId);
CREATE INDEX idx_UserDevices_DeviceId ON UserDevices(DeviceId);