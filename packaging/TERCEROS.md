# Componentes y atribuciones

- **RaspOdex:** código del proyecto, licencia MIT; véase `LICENSE`.
- **GeoNames:** `geonames.sqlite` es un índice derivado del volcado mundial `allCountries.zip`, filtrado a localidades pobladas y adaptado a SQLite mediante `tools/Build-GeoNamesIndex.py`. Datos © [GeoNames](https://www.geonames.org/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). La base conserva su atribución en la tabla `metadata`. Fecha exacta del volcado original: no registrada. Los datos se suministran sin garantía de exactitud o actualidad.
- **Procesamiento local de documentos.** PdfPig 0.1.15 y SQLitePCLRaw 2.1.13 usan Apache 2.0 según sus paquetes NuGet. El texto de Apache 2.0 se incluye en IA/LICENSE-Qwen.txt. Proyectos en https://github.com/UglyToad/PdfPig y https://github.com/ericsink/SQLitePCL.raw.
- **IA.** Qwen3.5-0.8B y proyector de visión. Consulta IA/LEEME.txt, IA/LICENSE-Qwen.txt y las licencias de llama.cpp, sus proveedores, Go y cpp-httplib en IA/motor.
- **Lectura de imágenes y metadatos.** La edición MSIX utiliza las API de Windows. La disponibilidad de OCR depende del idioma de Windows.
- **.NET / WPF:** runtime de Microsoft incluido en la publicación independiente. Los avisos correspondientes acompañan los archivos del runtime; consulta [.NET](https://github.com/dotnet/runtime).
- **Microsoft.Data.Sqlite / SQLite:** se usan para consultar el índice local. [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) y [SQLite](https://www.sqlite.org/copyright.html).
- **OpenStreetMap y Nominatim:** se usan solo al solicitar una consulta en línea. Datos © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright).

Las licencias de terceros no se sustituyen por la licencia MIT del código de RaspOdex.
