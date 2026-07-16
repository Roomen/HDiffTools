using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using HDiffTools.Core;

namespace HDiffTools.App;

public sealed class MainWindow : Window
{
    private readonly TextBox txtOldPath;
    private readonly TextBox txtNewPath;
    private readonly TextBox txtUserDefine;
    private readonly TextBox txtBlankPath;
    private readonly TextBox txtLog;
    private readonly CheckBox chkNoEncrypt;
    private readonly CheckBox chkCompress;
    private readonly CheckBox chkDiff;
    private readonly TextBlock lblBlank;
    private readonly Button btnBlank;

    public MainWindow()
    {
        Title = "HPatchLite 固件差分工具 v2.0.3";
        Width = 640;
        Height = 620;
        MinWidth = 560;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        // 内容延伸到标题栏，统一现代风格
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaChromeHints = Avalonia.Platform.ExtendClientAreaChromeHints.PreferSystemChrome;

        StackPanel root = new StackPanel
        {
            Margin = new Avalonia.Thickness(20, 32, 20, 20),
            Spacing = 10
        };

        txtOldPath = AddFileRow(root, "旧固件路径 (*_Release.bin):", null);
        txtNewPath = AddFileRow(root, "新固件路径 (*_Release.bin):", txtOldPath);

        root.Children.Add(new TextBlock { Text = "自定义信息 (UserDefine):" });
        txtUserDefine = new TextBox();
        root.Children.Add(txtUserDefine);

        StackPanel options = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 18,
            Margin = new Avalonia.Thickness(0, 8, 0, 0)
        };
        chkNoEncrypt = new CheckBox { Content = "生成原始包", IsChecked = false };
        chkCompress = new CheckBox { Content = "生成压缩包", IsChecked = true };
        chkDiff = new CheckBox { Content = "生成双向差分包", IsChecked = true };
        options.Children.Add(chkNoEncrypt);
        options.Children.Add(chkCompress);
        options.Children.Add(chkDiff);
        root.Children.Add(options);

        lblBlank = new TextBlock { Text = "BLANK.bin 路径 (留空使用内置文件):" };
        root.Children.Add(lblBlank);
        Grid blankRow = CreateFileRow();
        txtBlankPath = (TextBox)blankRow.Children[0];
        btnBlank = (Button)blankRow.Children[1];
        btnBlank.Click += async (_, _) => await SelectFile(txtBlankPath);
        root.Children.Add(blankRow);

        chkCompress.IsCheckedChanged += (_, _) => UpdateBlankVisibility();
        UpdateBlankVisibility();

        Button btnGo = new Button
        {
            Content = "开始生成",
            Height = 44,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = Brushes.LightGreen,
            Margin = new Avalonia.Thickness(0, 12, 0, 0)
        };
        btnGo.Click += OnStart;
        root.Children.Add(btnGo);

        txtLog = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap,
            FontFamily = new FontFamily("Consolas, Menlo, monospace"),
            Height = 160,
            Margin = new Avalonia.Thickness(0, 8, 0, 0)
        };
        root.Children.Add(txtLog);

        Content = root;
    }

    private TextBox AddFileRow(StackPanel root, string label, TextBox? relatedTextBox)
    {
        root.Children.Add(new TextBlock { Text = label });
        Grid row = CreateFileRow();
        TextBox textBox = (TextBox)row.Children[0];
        Button button = (Button)row.Children[1];
        button.Click += async (_, _) => await SelectFile(textBox, relatedTextBox);
        root.Children.Add(row);
        return textBox;
    }

    private static Grid CreateFileRow()
    {
        Grid grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,84"),
            ColumnSpacing = 10
        };
        TextBox textBox = new TextBox();
        Button button = new Button
        {
            Content = "...",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        Grid.SetColumn(textBox, 0);
        Grid.SetColumn(button, 1);
        grid.Children.Add(textBox);
        grid.Children.Add(button);
        return grid;
    }

    private async Task SelectFile(TextBox target, TextBox? relatedTextBox = null)
    {
        // 如果有关联文本框且路径有效，默认打开其父目录
        IStorageFolder? suggestedFolder = null;
        if (relatedTextBox != null && !string.IsNullOrWhiteSpace(relatedTextBox.Text))
        {
            string? relatedDir = Path.GetDirectoryName(relatedTextBox.Text);
            if (!string.IsNullOrWhiteSpace(relatedDir) && Directory.Exists(relatedDir))
            {
                suggestedFolder = await StorageProvider.TryGetFolderFromPathAsync(
                    new Uri("file://" + relatedDir));
            }
        }

        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            SuggestedStartLocation = suggestedFolder,
            FileTypeFilter = new List<FilePickerFileType>
            {
                new FilePickerFileType("bin文件")
                {
                    Patterns = new List<string> { "*.bin" }
                }
            }
        });

        if (files.Count > 0)
        {
            target.Text = files[0].Path.LocalPath;
        }
    }

    private void OnStart(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        string newFirmwarePath = txtNewPath.Text ?? string.Empty;
        if (!File.Exists(newFirmwarePath))
        {
            Log("请选择新固件！");
            return;
        }

        try
        {
            FirmwarePackageOptions options = new FirmwarePackageOptions
            {
                NewFirmwarePath = newFirmwarePath,
                OldFirmwarePath = txtOldPath.Text,
                BlankFilePath = txtBlankPath.Text,
                UserDefine = txtUserDefine.Text,
                GenerateOrigin = chkNoEncrypt.IsChecked == true,
                GenerateCompressed = chkCompress.IsChecked == true,
                GenerateBidirectionalDiff = chkDiff.IsChecked == true,
                ToolDirectory = AppContext.BaseDirectory
            };

            FirmwarePackageResult result = new FirmwarePackageBuilder().Build(options);
            foreach (string message in result.Messages)
            {
                Log(message);
            }
        }
        catch (Exception ex)
        {
            Log("异常: " + ex.Message);
        }
    }

    private void UpdateBlankVisibility()
    {
        bool visible = chkCompress.IsChecked == true;
        lblBlank.IsVisible = visible;
        txtBlankPath.IsVisible = visible;
        btnBlank.IsVisible = visible;
    }

    private void Log(string message)
    {
        txtLog.Text += $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
        txtLog.CaretIndex = txtLog.Text.Length;
    }
}
