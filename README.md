# RaspOdex

> [!WARNING]
> **RaspOdex todavía no tiene firma digital.** Windows puede mostrar «Editor desconocido» o bloquear la aplicación. Si se abre con normalidad, deja la seguridad como está. [Qué hacer si Windows bloquea RaspOdex](docs/INSTALACION.md#si-windows-bloquea-raspodex).

## Descargas para Windows x64

- **[Descargar versión estable 1.4.0](https://github.com/Ken-2026/RaspOdex/releases/tag/v1.4.0)** — paquete ZIP, recomendado para el renombrado de fotografías.
- **[Descargar última beta 1.5.0-beta.3](https://github.com/Ken-2026/RaspOdex/releases/tag/v1.5.0-beta.3)** — instalador EXE con OCR, reconocimiento de imágenes y recuperación de lotes. Versión experimental; prueba primero con copias.

[Ver todas las versiones](https://github.com/Ken-2026/RaspOdex/releases)

**🔔 Recibe avisos de nuevas versiones.** Inicia sesión en GitHub y, en la [página del proyecto](https://github.com/Ken-2026/RaspOdex), abre **Watch → Custom → Releases → Apply** (en español: Seguir → Personalizar → Publicaciones → Aplicar). Recibirás los avisos de nuevas publicaciones según tus preferencias de notificaciones, sin seguir todas las actividades del proyecto. [Cómo configurar los avisos](https://docs.github.com/es/subscriptions-and-notifications/how-tos/managing-subscriptions-for-activity-on-github/viewing-your-subscriptions).

> **Rama de desarrollo:** los modos de análisis visual y de documentos de esta rama son experimentales. Consulta [el estado de las pruebas](docs/ESTADO-IA-EXPERIMENTAL.md) antes de ejecutar este código.

## Novedades de la beta 1.5.0-beta.3

En **Ajustes** puedes elegir el modo sencillo o normal y guardar tus preferencias. La beta también incorpora detección de documentos, OCR local, mejoras en el análisis de fotos y recuperación de lotes interrumpidos. Consulta [los cambios, las pruebas y los límites conocidos](docs/BETA-1.5.md) antes de usarla con archivos importantes.

![Ilustración de RaspOdex: una carpeta azul con su símbolo y fotografías](docs/imagenes/raspodex-portada.png)

**Tus fotos tienen una historia. Dales un nombre que te ayude a encontrarlas.**

[English](README.en.md) · [Guía de uso](GUIA.md)

¿Has buscado una foto en tu galería y solo has encontrado nombres como `IMG_4812`? RaspOdex te ayuda a identificar muchas fotografías a la vez, incorporando información como el lugar y la fecha a sus nombres. Así podrás buscarlas por esas palabras en el Explorador o en una galería que permita buscar por nombre de archivo.

RaspOdex **cambia nombres de archivos**: no escribe etiquetas, palabras clave ni metadatos dentro de las fotografías. La capacidad de búsqueda depende de cada galería.

## Así se ve

![Vista real de RaspOdex con tres archivos de ejemplo y sus nuevos nombres preparados](docs/imagenes/raspodex-vista-previa.jpg)

*Captura de la versión 1.4.0 con archivos y datos EXIF de prueba. Los cambios se muestran antes de aplicarse.*

Por ejemplo, con el lugar elegido `Viaje` y la fecha de captura, la plantilla puede proponer:

```text
IMG_1001.jpg  →  Viaje_20240203_IMG_1001.jpg
```

## Descargar y empezar con la versión estable

Si prefieres la beta, descarga el instalador EXE desde la [página de la beta](https://github.com/Ken-2026/RaspOdex/releases/tag/v1.5.0-beta.3) y sigue sus instrucciones de instalación.

1. Descarga el paquete ZIP completo para **Windows x64** desde [la versión estable 1.4.0](https://github.com/Ken-2026/RaspOdex/releases/tag/v1.4.0).
2. Extrae **todo el ZIP** a una carpeta donde tengas permisos de escritura. Mantén juntas sus carpetas `tools` y `data`.
3. Abre `RaspOdex.exe`. El paquete completo incluye el entorno de .NET, ExifTool y el índice local de GeoNames; no necesitas instalarlos por separado.
4. Añade unas copias de fotos para probar. Elige **Automático · fecha y nombre** o construye una plantilla y revisa la columna **Nuevo nombre**. Los archivos solo cambian cuando pulsas **Renombrar**.

El ZIP es grande porque incluye un índice mundial para usar la ubicación sin conexión. La primera apertura puede tardar. El ejecutable no está firmado digitalmente y Windows puede mostrar un aviso de aplicación desconocida.

## Una forma práctica de identificar tus fotos

Puedes combinar país, ciudad, fecha, hora y nombre original sin hacerlo foto a foto. Por ejemplo:

```text
{pais}_{ciudad}_{fecha:yyyyMMdd_HHmmss}_{nombre}
```

La aplicación intenta obtener la fecha y las coordenadas de **cada fotografía**. Si tiene GPS, puede buscar sin Internet una localidad poblada cercana; después podrás buscar el nombre de esa localidad. El resultado es aproximado y no garantiza una dirección exacta o el nombre turístico esperado. Si falta GPS o algún dato, puedes usar valores manuales y revisar los avisos en la vista previa.

## Qué ofrece

- Renombrado por lotes con vista previa, búsqueda y sustitución, mayúsculas, numeración y expresiones regulares opcionales.
- Campos seleccionables: nombre, fecha, hora, día de la semana, país, ciudad, cámara y otros datos EXIF disponibles.
- Modo automático con fecha de captura o, si falta, fecha de modificación; puede añadir un sufijo cuando hay nombres repetidos.
- Consulta local de ubicaciones mediante GeoNames y consulta en línea opcional.
- Carpeta de salida en la **misma unidad** que los archivos originales, o conservación de sus carpetas. Al elegir salida se mueven los archivos, no se copian.
- Deshacer la última tanda durante la misma sesión si los archivos siguen disponibles y no han cambiado. El historial no se conserva al cerrar.

Esta versión está orientada y probada con **fotografías**. No anunciamos compatibilidad con otros tipos de archivo hasta comprobarla. La disponibilidad de fecha, cámara y ubicación depende de los metadatos de cada foto. Cambiar una extensión no convierte el formato.

## Privacidad y uso sin conexión

La lectura EXIF, el renombrado y la búsqueda local con GeoNames se realizan en el equipo. La consulta **en línea** es opcional: al elegirla y confirmarla se envían las coordenadas de la foto seleccionada a Nominatim/OpenStreetMap. Consulta [PRIVACIDAD.md](PRIVACIDAD.md).

## Código y licencias

El código fuente está en `src/Renombra`, escrito en C# y WPF para .NET 10. Consulta [CONTRIBUTING.md](CONTRIBUTING.md) y [GUIA.md](GUIA.md). Los datos de GeoNames y las dependencias de ejecución están en el ZIP completo, no en el repositorio Git.

El código del proyecto se distribuye bajo [MIT](LICENSE). ExifTool, Strawberry Perl, .NET, SQLite y GeoNames tienen sus propias licencias y atribuciones; véase [TERCEROS.md](TERCEROS.md).
