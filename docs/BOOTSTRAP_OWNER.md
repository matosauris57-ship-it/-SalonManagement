# Bootstrap del primer Owner (sin datos hardcodeados)

Ningún usuario, contraseña, email de staff ni dato de negocio se crea desde el código fuente.

## Primer arranque (tabla `Users` vacía)

Pasa el correo y la clave solo como variables de entorno del proceso. No las guardes en el código, en `appsettings` ni en User Secrets:

```powershell
$env:Seed__Enabled = "true"
$env:Seed__OwnerEmail = "TU_EMAIL_REAL"
$env:Seed__OwnerPassword = "TU_CLAVE_FUERTE_12+"
$env:Jwt__Key = "TU_CLAVE_JWT_DE_AL_MENOS_32_CARACTERES"
```

Política de password: mínimo 12 caracteres, mayúscula, minúscula, dígito y carácter especial.

1. Arranca la API.
2. Inicia sesión y **cambia la contraseña** (`MustChangePassword`).
3. Desactiva el bootstrap:

```powershell
$env:Seed__Enabled = "false"
Remove-Item Env:Seed__OwnerEmail, Env:Seed__OwnerPassword -ErrorAction SilentlyContinue
```

## Datos del salón

Staff, clientes, servicios, citas, ventas, etc. se crean **solo** por la API / UI autenticada.  
`SalonSeeder` es un no-op a propósito (sin demo data).

## Producción

- `Seed:Enabled=false` salvo el bootstrap inicial vía env (`Seed__Enabled`, `Seed__OwnerEmail`, `Seed__OwnerPassword`).
- `Jwt:Key` solo por variable de entorno o almacén del entorno (Key Vault). No en el repositorio ni en User Secrets.
