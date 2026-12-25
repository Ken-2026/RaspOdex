# Instalar RaspOdex en Windows

> [!WARNING]
> **El instalador de la beta 1.5.0-beta.3 y RaspOdex están sin firmar.** Windows no puede comprobar la identidad del editor mediante una firma digital. Descarga los archivos únicamente de las [versiones oficiales del proyecto](https://github.com/Ken-2026/RaspOdex/releases).

## Si Windows bloquea RaspOdex

Un aviso de «Editor desconocido» no significa necesariamente que el Control inteligente de aplicaciones haya bloqueado el programa. Si RaspOdex funciona, no necesitas cambiar ningún ajuste.

Si el mensaje menciona expresamente **Control inteligente de aplicaciones** en Windows 11, abre **Seguridad de Windows → Control de aplicaciones y explorador → Configuración de Control inteligente de aplicaciones**. Comprueba el estado antes de decidir.

**La opción más segura es mantener la protección y esperar una versión firmada.** Si prefieres comunicar el bloqueo, [abre una incidencia](https://github.com/Ken-2026/RaspOdex/issues/new) con el mensaje de Windows y la versión de RaspOdex. Omite datos personales.

En esa pantalla, la opción **Desactivado** requiere confirmación. Afecta a todas las aplicaciones del equipo. No crea una excepción para RaspOdex. Mientras esté desactivado se pierde una barrera frente a programas maliciosos o de origen desconocido. Las actualizaciones recientes permiten volver a elegir **Activado** en equipos compatibles, pero en otras configuraciones puede ser necesario restablecer o reinstalar Windows. Comprueba qué indica tu equipo antes de cambiar nada.

No desactives el antivirus. Si hay una detección de malware, detén la instalación. Consulta las [preguntas frecuentes de Microsoft](https://support.microsoft.com/es-es/windows/security/threat-malware-protection/smart-app-control-frequently-asked-questions).

## Instalador de la beta 3 para Windows x64

Estas instrucciones corresponden al archivo EXE de la beta, no al ZIP de la versión 1.4.0. El instalador incluye .NET, la IA local y la base geográfica. Ocupa unos 956 MB y los archivos instalados suman unos 1,6 GB. El OCR y algunos formatos de imagen dependen de los idiomas y códecs de Windows.

1. Guarda tus lotes y cierra RaspOdex.
2. Abre el instalador y elige los accesos que quieras. Se instala para tu cuenta, sin solicitar permisos de administrador. Si ya hay un acceso o una integración manual, el instalador puede conservarlos.
3. Para empezar, selecciona **Ajustes → Modo sencillo**. Prueba con copias y revisa la vista previa antes de aplicar cambios.
4. Para quitar la aplicación, busca RaspOdex en **Configuración → Aplicaciones → Aplicaciones instaladas**. Los ajustes y lotes personales se conservan.

La huella SHA-256 sirve para comprobar que tienes la misma compilación. No sustituye a la firma digital ni acredita que un programa sea seguro.

Archivo de referencia de esta compilación local

```text
E2483ECCBD180DC1740DDAAEE4F26D5C66B0FF0E7DB81F8B07FC52F26BC82C24  RaspOdex-1.5.0-beta.3-Windows-x64.exe
```
