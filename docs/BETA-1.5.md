# RaspOdex 1.5.0-beta.3

Esta versión de desarrollo reúne los cambios posteriores a 1.4.0. Prueba el flujo con copias y revisa la vista previa antes de aplicar cambios.

## Ajustes y facilidad de uso

- El modo normal mantiene todas las herramientas visibles. El modo sencillo incluye una guía breve y permite desplegar las opciones avanzadas. Mantiene visibles las reglas de búsqueda activas y la carpeta de salida si está configurada.
- Puedes recordar si quieres incluir subcarpetas, abrir automáticamente los documentos y mostrar los datos de la foto seleccionada. Las preferencias se guardan en el perfil local de Windows, en RaspOdex/ajustes.v1.json.
- La explicación del lector de metadatos de Windows se ha trasladado a Ajustes. Ocultar el panel conserva los datos de las fotos.
- Desde «Contactar con el desarrollador» puedes preparar una incidencia en GitHub o un borrador de correo si la compilación tiene configurado el destinatario.

## Fotos y documentos

- Al abrir un lote formado solo por PDF, DOCX o TXT con ambas listas vacías, la aplicación puede pasar a Documentos. Los lotes mixtos se mantienen juntos.
- En Fotos, «Detectar documentos en fotos» usa OCR local para proponer el tipo de documento y la fecha disponible. Si no reconoce un documento, continúa con el análisis visual. Esta opción es incompatible con Gemini.
- El modelo visual integrado intenta identificar el tipo de imagen, el sujeto y un detalle en una sola consulta. Puede equivocarse o dejar una propuesta vacía. Revisa los nombres antes de aplicarlos.
- La variante de Windows utiliza lectores nativos para OCR, PDF y metadatos. Añade lectura de coordenadas en determinados MP4 y distingue la fecha de codificación de la de captura.

## Lotes y recuperación

Puedes guardar y reanudar un lote por modo, aplicar cambios a la selección o a los archivos preparados y reintentar errores. Un registro local permite intentar recuperar operaciones interrumpidas. Conserva una copia independiente de los originales.

## Qué se comprobó

En la beta 3 se comprobó el guardado y la reapertura de Ajustes, el despliegue de herramientas y el arranque en Windows. En la beta 2 se probaron muestras sintéticas de HEIC, GPS en MP4, PDF escaneado, una factura en imagen y la apertura de selecciones múltiples.

**Incidencia abierta.** Las pruebas de recuperación de la beta 2 pasaron en una carpeta temporal. En el directorio de desarrollo se detuvieron al detectar una fecha de modificación distinta. Se desconoce la causa. No se ha certificado la recuperación completa desde la interfaz, el ciclo de instalación en un equipo limpio ni el funcionamiento íntegro sin conexión.

## Compilación

En Windows con el SDK de .NET y los componentes de escritorio para .NET 10, ejecuta desde la raíz del repositorio

```powershell
dotnet build src/Renombra -c Release -p:StoreBuild=true
```

La propiedad opcional de MSBuild `SupportEmail` configura el destinatario del correo. Su valor queda incorporado al ensamblado. Los modelos locales, el motor de inferencia y los datos geográficos se distribuyen por separado. El script de empaquetado espera las carpetas IA y data dentro de Entrega.

El auxiliar experimental de selección múltiple para el menú clásico de Windows está en `packaging/Menu.cs`. Se utiliza como RaspOdexMenu.exe y requiere un registro independiente del menú por usuario. La compilación de la aplicación no instala esa integración.

## Instalador de escritorio

Consulta la [guía de instalación y el aviso sobre la falta de firma digital](INSTALACION.md). El instalador de escritorio añade el auxiliar del menú junto al ejecutable y ofrece registrar la integración por usuario. El empaquetado MSIX es independiente.

Para generar el instalador, utiliza PowerShell 7, Inno Setup 7 y una carpeta de recursos que contenga exclusivamente los directorios IA y data preparados para distribución. Revisa las licencias y el contenido de ambos antes de distribuir el paquete.

```powershell
./packaging/Installer.ps1 -Compiler "C:\ruta\ISCC.exe" -Assets "C:\ruta\recursos"
```

La prueba local de instalación silenciosa en una carpeta separada verificó los 457 archivos por SHA-256, el acceso de Inicio, la apertura de dos documentos con el auxiliar y la desinstalación. Queda por probar el asistente interactivo, la creación de los accesos opcionales en una cuenta nueva, la actualización y un Windows limpio.
