using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Renombra;

public partial class FeedbackWindow : Window
{
    private const string NewIssue = "https://github.com/Ken-2026/RaspOdex/issues/new";

    public FeedbackWindow(bool documents)
    {
        InitializeComponent();
        var version = typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];
        ContextLabel.Text = $"RaspOdex {version} · {(documents ? "Documentos" : "Fotos y multimedia")}";
    }

    private void ChangeKind(object sender, SelectionChangedEventArgs e)
    {
        if (Prompt != null)
            Prompt.Content = Kind.SelectedIndex == 0 ? "¿Qué hiciste, qué esperabas y qué ocurrió?" : "¿Qué te gustaría hacer y para qué te serviría?";
    }

    private string ReportSubject => $"[{(Kind.SelectedIndex == 0 ? "Fallo" : "Mejora")}] {Subject.Text.Trim()}";
    private string ReportBody => $"{Details.Text.Trim()}\r\n\r\n{ContextLabel.Text}";

    private bool ReportReady()
    {
        if (string.IsNullOrWhiteSpace(Subject.Text) || string.IsNullOrWhiteSpace(Details.Text))
        {
            Status.Text = "Completa el asunto y la descripción.";
            if (string.IsNullOrWhiteSpace(Subject.Text)) Subject.Focus();
            else Details.Focus();
            return false;
        }
        return true;
    }

    private void OpenEmail(object sender, RoutedEventArgs e)
    {
        if (!ReportReady()) return;
        var recipient = typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "SupportEmail")?.Value;
        if (string.IsNullOrWhiteSpace(recipient))
        {
            Status.Text = "Esta compilación no tiene correo configurado. Puedes abrir una incidencia en GitHub.";
            return;
        }
        var subject = Uri.EscapeDataString("RaspOdex " + ReportSubject);
        var draft = $"mailto:{recipient}?subject={subject}";
        var fullDraft = draft + "&body=" + Uri.EscapeDataString(ReportBody);
        var longReport = fullDraft.Length > 1900;
        if (longReport && MessageBox.Show(this,
            "El informe es largo. ¿Copiarlo al portapapeles para que puedas pegarlo en el borrador?",
            "Escribir por correo", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        try
        {
            if (longReport) Clipboard.SetText(ReportBody);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            Status.Text = "El portapapeles está ocupado. Vuelve a intentarlo.";
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(longReport ? draft : fullDraft) { UseShellExecute = true });
            Status.Text = longReport ? "Pega el informe en el borrador antes de enviarlo." :
                "Revisa el borrador y envíalo desde tu aplicación de correo.";
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException)
        {
            Status.Text = "Configura una aplicación de correo predeterminada o usa GitHub.";
        }
    }

    private void CopyReport(object sender, RoutedEventArgs e)
    {
        if (!ReportReady()) return;
        try
        {
            Clipboard.SetText(ReportSubject + "\r\n\r\n" + ReportBody);
            Status.Text = "Informe copiado. Abre GitHub y pega el texto en la descripción.";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            Status.Text = "El portapapeles está ocupado. Vuelve a intentarlo.";
        }
    }

    private void OpenDraft(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(NewIssue) { UseShellExecute = true });
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Status.Text = "Abre github.com/Ken-2026/RaspOdex/issues/new en tu navegador.";
        }
    }
}
