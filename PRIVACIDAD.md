# Privacidad

RaspOdex lee en el equipo los archivos y metadatos para preparar la vista previa. Renombrar cambia el nombre o la ruta de los archivos seleccionados; elegir carpeta de salida los mueve dentro de la misma unidad. La búsqueda local consulta un índice GeoNames incluido y no necesita Internet.

La opción de búsqueda de ubicación **en línea** es voluntaria y solicita confirmación. Envía al servicio público Nominatim las coordenadas de la foto seleccionada, no la foto ni su nombre. Las coordenadas pueden revelar dónde fue tomada la foto. El servicio externo puede recibir información técnica habitual de una conexión, como la dirección IP. Consulta [Nominatim](https://nominatim.org/) y [OpenStreetMap](https://www.openstreetmap.org/copyright).

Las plantillas y los lotes que guardes se almacenan en el perfil local de Windows. Los archivos fotos.json y documentos.json pueden contener rutas, extractos de texto, metadatos, propuestas y operaciones para deshacer. Cada guardado sustituye el anterior del mismo modo. Puedes eliminar los archivos guardados desde la carpeta local de datos de RaspOdex.

El motor de IA integrado procesa las miniaturas y el texto en el equipo mediante un proceso local que escucha en la dirección de bucle local. La edición MSIX utiliza los lectores de Windows para obtener metadatos y reconocer texto. El reconocimiento depende de los idiomas y códecs de Windows disponibles en el dispositivo.

Desde Ajustes puedes preparar un borrador de correo o copiar el informe y abrir GitHub. El informe contiene lo que escribas, la versión y el modo de la aplicación. Si lo envías por correo, el desarrollador recibirá también tu dirección de remitente. Las incidencias publicadas en GitHub son públicas. Evita incluir datos personales y claves. El contenido copiado puede permanecer en el historial del portapapeles de Windows.

Las casillas **Usar Gemini en línea** son opcionales. Antes de cada lote, RaspOdex solicita una clave y muestra una confirmación: enviará a Google una miniatura JPEG por imagen o hasta 12.000 caracteres de texto extraído por documento. La clave se envía en la cabecera de la solicitud y esta función no la guarda en disco. El modo Gemini no cambia automáticamente al modo local si falla. Estas funciones no forman parte de la versión descargable 1.4.0.
