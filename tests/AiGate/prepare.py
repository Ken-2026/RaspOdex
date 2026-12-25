from pathlib import Path
src=Path('src/Renombra')
ui=(src/'MainWindow.xaml.cs').read_text()
photo=(src/'Core/PhotoVision.cs').read_text()
doc=(src/'Core/DocumentAnalyzer.cs').read_text()
test=Path('tests/AiGate')
out=Path('artifacts/qa-private/ai-gate')
out.mkdir(exist_ok=True)
def gate(name):
 i=ui.index('if ('+name+'Gemini.IsChecked')
 return ui[ui.rindex('string? geminiKey',0,i):ui.index('        }',i)+9]
photo=photo.replace('using System.Windows.Media.Imaging;','')
photo=photo[:photo.index('    private static readonly HttpClient')]+'    static FakeClient Client=new();\n'+photo[photo.index('    public const string Model'):]
photo=photo[:photo.index('            if (!Supports')]+'            byte[] thumbnail=[1,2,3]; var snapshot=FileStamp.Capture(path);\n'+photo[photo.index('            token.ThrowIfCancellationRequested();',photo.index('thumbnail = buffer')):]
doc=doc[doc.index('public sealed record DocumentAnalysis'):doc.index('public static class DocumentAnalyzer')]
real=(src/'Core/DocumentAnalyzer.cs').read_text()
block=real[real.index('            if (preferences.UseAi'):real.index('            if (FileStamp.Capture',real.index('            if (preferences.UseAi'))]
assert 'HttpClient' not in photo and 'GeminiAi.GenerateAsync' in photo
(out/'Probe.cs').write_text(photo+doc+(test/'Harness.txt').read_text().replace('PHOTO_GATE',gate('Photo')).replace('DOC_GATE',gate('Doc')).replace('DOC_BLOCK',block))
(out/'Probe.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><OutputType>Exe</OutputType></PropertyGroup></Project>')
