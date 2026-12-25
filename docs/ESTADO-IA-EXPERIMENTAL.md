# Estado del análisis visual y de documentos

Esta rama contiene una **implementación experimental** encima de RaspOdex 1.4.0. No sustituye la versión estable ni ofrece instalador o binarios descargables.

## Funciones presentes en el código

- Dos modos separados en la interfaz: fotografías y documentos PDF/DOCX.
- Análisis visual local con Ollama y propuesta de nombre `{imagen}`. OCR de texto visible opcional con Tesseract.
- Extracción local de texto y campos para PDF, DOCX, TXT e imágenes con texto, con propuesta de nombre `{contenido}`. Para PDF escaneados se renderizan las páginas con Windows.Data.Pdf y se extrae el texto con Tesseract.
- Uso opcional de Gemini para miniaturas de fotos o texto de documentos, tras una confirmación por lote. Consulta [privacidad](../PRIVACIDAD.md).
- Vista previa antes de renombrar y verificación de que el archivo no cambió desde el análisis.

## Comprobado el 16 de noviembre de 2026

- La copia exacta del código de esta rama compila con .NET 10 para Windows, sin advertencias ni errores, usando una sola tarea de compilación.
- El motor de renombrado de la versión 1.4.0 pasó 19 comprobaciones con archivos temporales: vista previa, intercambio de nombres, deshacer, colisiones y detección de cambios externos.
- El analizador de documentos de esta rama leyó un PDF con texto y un DOCX ficticios y propuso `Factura` en ambos. Rechazó un PDF averiado con un error controlado.
- Se revisó el conjunto de archivos para evitar incluir fotografías, documentos, modelos, claves o paquetes generados.

## Pendiente para una versión pública

- Pruebas completas de los botones de fotos y documentos, OCR, instalación de Ollama y modelos, y respuestas reales de Gemini.
- Pruebas de renombrado y deshacer con propuestas visuales y documentales en una copia aislada de archivos.
- Empaquetado reproducible, revisión de licencias de PdfPig, Poppler, Tesseract y modelos, y solución para la política de Control de aplicaciones de Windows. Este PC bloqueó el instalador sin firma con eventos 3033 y 3077.
- La prueba del PDF escaneado con OCR y el flujo completo de la interfaz siguen pendientes. Una nueva DLL de pruebas y un arnés WPF fueron bloqueados por la misma política; la lectura de los dos documentos anteriores sí se ejecutó desde una DLL de consola.

No utilices documentos personales para completar estas pruebas. La [versión 1.4.0](https://github.com/Ken-2026/RaspOdex/releases/tag/v1.4.0) sigue siendo la opción publicada para fotografías.

## Punto de control · PDF escaneado, modo Documentos

El estado anterior describe pruebas del PDF con texto y DOCX. El arnés PdfOcrSmoke comprueba solo el caso positivo. La variante STORE_BUILD utiliza Windows.Data.Pdf y Windows.Media.Ocr. El analizador ya rechaza texto vacío y fallos del lector antes de invocar IA. Se conservó ese flujo. DocAi ahora inicia desmarcada porque, si hay texto y falta el modelo integrado, la opción activa podía consultar Ollama. Gemini sigue requiriendo selección explícita.

tests/PdfLocal enlaza DocumentAnalyzer y Store/PhotoOcr reales en consola sin WPF, con auxiliar propio, control SHA-256 y sustitutos de IA que contabilizan cualquier llamada. sample.py generó dos PDF sintéticos de imagen. artifacts/qa-private/pdf-local.log, salida 0. OCR Windows real propuso Factura, página blanca sin propuesta y error de auxiliar simulado sin propuesta. Cero llamadas IA en los tres casos, contenido intacto. Los controles de inicio se revisaron estáticamente. No se simuló la ausencia del idioma en Windows propiamente dicha ni se probó la ventana y su proceso auxiliar WPF. Pendiente comprobarlos en un entorno autorizado con y sin idioma OCR disponible.

## Punto de control · consentimiento de Gemini en fotos y documentos

Revisión estática. MainWindow solicita confirmación solo si la casilla Gemini está activa. Cerrar el diálogo devuelve null y ambos manejadores salen antes del bucle. En modo local se pasa null. PhotoVision y DocumentAnalyzer solo llaman a Gemini con clave no nula. Fallo HTTP o respuesta vacía no JSON desembocan en error sin propuesta. Un objeto JSON válido sin campos útiles puede conservar propuestas documentales basadas en reglas locales sobre texto real. No se verificó la interfaz ni el tráfico. Sin cambios de producción.

Único caso de aceptación pendiente en entorno autorizado. Desde la raíz generar con python tests/AiGate/prepare.py y ejecutar dotnet run --project artifacts/qa-private/ai-gate --no-restore si ya está compilado con el SDK 10. El generador extrae las decisiones actuales y sustituye WPF, clientes y entradas por dobles, sin imágenes ni documentos reales. Exigir ocho PASS y código 0, dos modos por cuatro situaciones. Cancelar y local deben registrar mockRemote=0. Fallo y respuesta vacía deben devolver error sin propuesta. Aquí compiló, pero Control de aplicaciones bloqueó Probe.exe antes de ejecutar el caso. Salida 1 en artifacts/qa-private/ai-gate.log. No repetir en el equipo bloqueado.
