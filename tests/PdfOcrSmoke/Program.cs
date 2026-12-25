using Renombra.Core;
if (args.Length != 1) { Console.Error.WriteLine("Indica la ruta del PDF de prueba."); return 2; }
var options = new DocumentPreferences(true,true,true,false,false,false,false,false);
var result = await DocumentAnalyzer.AnalyzeAsync(args[0], options);
Console.WriteLine($"Método: {result.Method}\nPropuesta: {result.SuggestedName}\nError: {result.Error}");
if (result.Error.Length != 0 || !result.Method.Contains("PDF con OCR") || !result.SuggestedName.Contains("Factura", StringComparison.OrdinalIgnoreCase)) return 1;
return 0;
