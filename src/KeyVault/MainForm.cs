using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using KeyVault.Models;
using KeyVault.Services;

namespace KeyVault;

public sealed class MainForm : Form
{
    private readonly EntryStore _store = new();
    private readonly DataGridView _grid = new();
    private readonly TextBox _searchTextBox = new();
    private readonly CheckBox _showKeysCheckBox = new();
    private readonly Label _statusLabel = new();
    private readonly Button _addButton = new();
    private readonly Button _editButton = new();
    private readonly Button _deleteButton = new();
    private List<ProviderEntry> _entries = new();
    private bool _showKeys;
    private bool _loadFailed;

    public MainForm()
    {
        Text = "KeyVault - LLM Provider QuickCopy";
        Width = 1100;
        Height = 600;
        MinimumSize = new Size(850, 450);
        StartPosition = FormStartPosition.CenterScreen;
        WindowCaptureProtection.Apply(this);
        BuildLayout();
        Load += (_, _) => LoadEntries();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(10)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false
        };
        ConfigureButton(_addButton, "Add", AddEntry);
        ConfigureButton(_editButton, "Edit", EditEntry);
        ConfigureButton(_deleteButton, "Delete", DeleteEntry);
        toolbar.Controls.Add(_addButton);
        toolbar.Controls.Add(_editButton);
        toolbar.Controls.Add(_deleteButton);

        var searchLabel = new Label
        {
            Text = "Search:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(12, 7, 4, 0)
        };
        _searchTextBox.Width = 220;
        _searchTextBox.Anchor = AnchorStyles.Left;
        _searchTextBox.TextChanged += (_, _) => RefreshGrid();
        toolbar.Controls.Add(searchLabel);
        toolbar.Controls.Add(_searchTextBox);

        _showKeysCheckBox.Text = "Show API keys";
        _showKeysCheckBox.AutoSize = true;
        _showKeysCheckBox.Margin = new Padding(12, 6, 0, 0);
        _showKeysCheckBox.CheckedChanged += (_, _) =>
        {
            _showKeys = _showKeysCheckBox.Checked;
            RefreshGrid();
        };
        toolbar.Controls.Add(_showKeysCheckBox);

        ConfigureGrid();
        _statusLabel.AutoSize = true;
        _statusLabel.Margin = new Padding(0, 8, 0, 0);

        root.Controls.Add(toolbar, 0, 0);
        root.Controls.Add(_grid, 0, 1);
        root.Controls.Add(_statusLabel, 0, 2);
        Controls.Add(root);
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoGenerateColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.BorderStyle = BorderStyle.None;
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Provider",
            HeaderText = "Provider",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 25F
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Endpoint",
            HeaderText = "Endpoint",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 35F
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "ApiKey",
            HeaderText = "API key",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 30F
        });
        _grid.Columns.Add(new DataGridViewButtonColumn
        {
            Name = "CopyEndpoint",
            HeaderText = "Endpoint action",
            Text = "Copy",
            UseColumnTextForButtonValue = true,
            Width = 85
        });
        _grid.Columns.Add(new DataGridViewButtonColumn
        {
            Name = "CopyApiKey",
            HeaderText = "API key action",
            Text = "Copy",
            UseColumnTextForButtonValue = true,
            Width = 85
        });
        _grid.CellContentClick += OnCellContentClick;
        _grid.SelectionChanged += (_, _) => UpdateSelectionState();
    }

    private static void ConfigureButton(Button button, string text, Action action)
    {
        button.Text = text;
        button.AutoSize = true;
        button.Margin = new Padding(0, 0, 6, 6);
        button.Click += (_, _) => action();
    }

    private void LoadEntries()
    {
        try
        {
            _entries = _store.Load().ToList();
            _loadFailed = false;
        }
        catch (Exception ex)
        {
            _entries = new List<ProviderEntry>();
            _loadFailed = true;
            MessageBox.Show(
                this,
                "KeyVault could not unlock its local storage. Existing data has not been changed.\n\n" + ex.Message,
                "KeyVault",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        RefreshGrid();
        UpdateSelectionState();
    }

    private void RefreshGrid()
    {
        Guid? selectedId = _grid.SelectedRows.Count == 1 && _grid.SelectedRows[0].Tag is ProviderEntry selected
            ? selected.Id
            : null;
        string query = _searchTextBox.Text.Trim();
        IEnumerable<ProviderEntry> visibleEntries = _entries;
        if (query.Length > 0)
        {
            visibleEntries = visibleEntries.Where(entry =>
                entry.Provider.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                entry.Endpoint.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        _grid.Rows.Clear();
        int visibleCount = 0;
        foreach (var entry in visibleEntries)
        {
            int rowIndex = _grid.Rows.Add();
            DataGridViewRow row = _grid.Rows[rowIndex];
            row.Tag = entry;
            row.Height = 30;
            row.Cells["Provider"].Value = entry.Provider;
            row.Cells["Endpoint"].Value = entry.Endpoint;
            row.Cells["ApiKey"].Value = string.IsNullOrEmpty(entry.ApiKey)
                ? "—"
                : _showKeys ? entry.ApiKey : "••••••••••••";
            visibleCount++;
        }

        DataGridViewRow? rowToSelect = null;
        if (selectedId.HasValue)
        {
            rowToSelect = _grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row =>
                row.Tag is ProviderEntry entry && entry.Id == selectedId.Value);
        }

        rowToSelect ??= _grid.Rows.Count > 0 ? _grid.Rows[0] : null;
        if (rowToSelect is not null)
        {
            _grid.ClearSelection();
            rowToSelect.Selected = true;
            _grid.CurrentCell = rowToSelect.Cells["Provider"];
        }

        if (_loadFailed)
        {
            _statusLabel.Text = "Storage unavailable";
        }
        else
        {
            string entryLabel = _entries.Count == 1 ? "entry" : "entries";
            _statusLabel.Text = visibleCount == _entries.Count
                ? $"{_entries.Count} {entryLabel}"
                : $"{visibleCount} of {_entries.Count} {entryLabel}";
        }

        UpdateSelectionState();
    }

    private void UpdateSelectionState()
    {
        bool hasSelection = !_loadFailed && _grid.SelectedRows.Count == 1;
        _addButton.Enabled = !_loadFailed;
        _editButton.Enabled = hasSelection;
        _deleteButton.Enabled = hasSelection;
    }

    private void AddEntry()
    {
        if (_loadFailed)
        {
            return;
        }

        using var dialog = new EntryEditForm();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Entry is not { } entry)
        {
            return;
        }

        var updated = new List<ProviderEntry>(_entries) { entry };
        if (!TrySave(updated))
        {
            return;
        }

        _entries = updated;
        RefreshGrid();
        SelectEntry(entry.Id);
    }

    private void EditEntry()
    {
        if (_grid.SelectedRows.Count != 1 || _grid.SelectedRows[0].Tag is not ProviderEntry selected)
        {
            return;
        }

        using var dialog = new EntryEditForm(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Entry is not { } replacement)
        {
            return;
        }

        var updated = _entries.Select(entry => entry.Id == selected.Id ? replacement : entry).ToList();
        if (!TrySave(updated))
        {
            return;
        }

        _entries = updated;
        RefreshGrid();
        SelectEntry(selected.Id);
    }

    private void DeleteEntry()
    {
        if (_grid.SelectedRows.Count != 1 || _grid.SelectedRows[0].Tag is not ProviderEntry selected)
        {
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            $"Delete '{selected.Provider}'? This cannot be undone.",
            "Delete provider",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        var updated = _entries.Where(entry => entry.Id != selected.Id).ToList();
        if (!TrySave(updated))
        {
            return;
        }

        _entries = updated;
        RefreshGrid();
    }

    private bool TrySave(IReadOnlyCollection<ProviderEntry> entries)
    {
        try
        {
            _store.Save(entries);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                "KeyVault could not save your changes. Your previous stored data has not been replaced.\n\n" + ex.Message,
                "KeyVault",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return false;
        }
    }

    private void SelectEntry(Guid id)
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.Tag is ProviderEntry entry && entry.Id == id)
            {
                _grid.ClearSelection();
                row.Selected = true;
                _grid.CurrentCell = row.Cells["Provider"];
                return;
            }
        }
    }

    private void OnCellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count)
        {
            return;
        }

        if (_grid.Rows[e.RowIndex].Tag is not ProviderEntry entry)
        {
            return;
        }

        string columnName = _grid.Columns[e.ColumnIndex].Name;
        if (columnName == "CopyEndpoint")
        {
            CopyText(entry.Endpoint, "Endpoint");
        }
        else if (columnName == "CopyApiKey")
        {
            CopyText(entry.ApiKey, "API key");
        }
    }

    private void CopyText(string value, string name)
    {
        if (string.IsNullOrEmpty(value))
        {
            _statusLabel.Text = $"No {name} stored.";
            return;
        }

        try
        {
            Clipboard.SetText(value);
            _statusLabel.Text = $"{name} copied to clipboard.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                "The clipboard could not be updated.\n\n" + ex.Message,
                "KeyVault",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
