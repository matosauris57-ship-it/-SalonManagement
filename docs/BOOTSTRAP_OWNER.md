# Bootstrap del primer Owner (sin datos hardcodeados)

Ningún usuario, contraseña, email de staff ni dato de negocio se crea desde el código fuente.

## Primer arranque (tabla `Users` vacía)

Usa **User Secrets** o variables de entorno (nunca commits):

```powershell
cd Salon.API
dotnet user-secrets set "Seed:Enabled" "true"
dotnet user-secrets set "Seed:OwnerEmail" "TU_EMAIL_REAL"
dotnet user-secrets set "Seed:OwnerPassword" "TU_CLAVE_FUERTE_12+"
```

Política de password: mínimo 12 caracteres, mayúscula, minúscula, dígito y carácter especial.

1. Arranca la API.
2. Inicia sesión y **cambia la contraseña** (`MustChangePassword`).
3. Desactiva el bootstrap:

```powershell
dotnet user-secrets set "Seed:Enabled" "false"
```

## Datos del salón

Staff, clientes, servicios, citas, ventas, etc. se crean **solo** por la API / UI autenticada.  
`SalonSeeder` es un no-op a propósito (sin demo data).

## Producción

- `Seed:Enabled=false` salvo el bootstrap inicial vía env (`Seed__Enabled`, `Seed__OwnerEmail`, `Seed__OwnerPassword`).
- `Jwt:Key` desde secretos / Key Vault.
