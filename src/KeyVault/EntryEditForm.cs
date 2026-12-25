using System;
using System.Drawing;
using System.Windows.Forms;
using KeyVault.Models;
using KeyVault.Services;

namespace KeyVault;

public sealed class EntryEditForm : Form
{
    private readonly Guid _originalId;
    private readonly TextBox _providerTextBox = new();
    private readonly TextBox _endpointTextBox = new();
    private readonly TextBox _apiKeyTextBox = new();
    private readonly CheckBox _showKeyCheckBox = new();

    public EntryEditForm(ProviderEntry? entry = null)
    {
        _originalId = entry?.Id ?? Guid.NewGuid();
        Text = entry is null ? "Add provider" : "Edit provider";
        Width = 560;
        Height = 290;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        WindowCaptureProtection.Apply(this);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int i = 0; i < 5; i++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        AddRow(layout, 0, "Provider:", _providerTextBox);
        AddRow(layout, 1, "Endpoint:", _endpointTextBox);
        AddRow(layout, 2, "API key (optional):", _apiKeyTextBox);
        _apiKeyTextBox.UseSystemPasswordChar = true;

        _showKeyCheckBox.Text = "Show API key";
        _showKeyCheckBox.AutoSize = true;
        _showKeyCheckBox.CheckedChanged += (_, _) => _apiKeyTextBox.UseSystemPasswordChar = !_showKeyCheckBox.Checked;
        layout.Controls.Add(_showKeyCheckBox, 1, 3);

        var saveButton = new Button { Text = "Save", AutoSize = true };
        var cancelButton = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        saveButton.Click += SaveButton_Click;
        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false
        };
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);
        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        if (entry is not null)
        {
            _providerTextBox.Text = entry.Provider;
            _endpointTextBox.Text = entry.Endpoint;
            _apiKeyTextBox.Text = entry.ApiKey;
        }
    }

    public ProviderEntry? Entry { get; private set; }

    private static void AddRow(TableLayoutPanel layout, int row, string labelText, Control control)
    {
        var label = new Label { Text = labelText, AutoSize = true, Anchor = AnchorStyles.Left };
        control.Dock = DockStyle.Fill;
        layout.Controls.Add(label, 0, row);
        layout.Controls.Add(control, 1, row);
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        string provider = _providerTextBox.Text.Trim();
        string endpoint = _endpointTextBox.Text.Trim();
        string apiKey = _apiKeyTextBox.Text.Trim();
        if (provider.Length == 0)
        {
            ShowValidation("Enter a provider name.");
            return;
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            ShowValidation("Enter a valid absolute HTTP or HTTPS endpoint.");
            return;
        }

        Entry = new ProviderEntry
        {
            Id = _originalId,
            Provider = provider,
            Endpoint = endpoint,
            ApiKey = apiKey
        };
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ShowValidation(string message)
    {
        MessageBox.Show(this, message, "KeyVault", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
