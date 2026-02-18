using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.IO;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace ZeliardSafeFileEditor
{
    public sealed class MainWindow : Window
    {
        private byte[] saveData = new byte[256];
        private string filePath = string.Empty;

        private NumberBox nudGold, nudBank, nudAlmas, nudLifeCur, nudLifeMax, nudShieldCur, nudShieldMax;
        private NumberBox nudSword, nudShield, nudKeys, nudLionKeys, nudJewels;
        private NumberBox[] nudShoes = new NumberBox[5];
        private NumberBox[] nudInv = new NumberBox[5];
        private NumberBox[] nudMagicUses = new NumberBox[7];
        private NumberBox[] nudMagicMax = new NumberBox[7];
        private CheckBox[] chkMagicActive = new CheckBox[7];
        private CheckBox chkCrestGlory, chkHeroCrest;

        private const int LabelToControlGap = 8;

        public MainWindow()
        {
            this.Title = "Zeliard Save File Editor";
            //this.AppWindow.Resize(new Windows.Graphics.SizeInt32(1024, 768));

            InitializeControls();
        }

        private void InitializeControls()
        {
            // Per-column tunable widths
            // NumericUpDown widths
            int nudWidthLeft = 200;   // Stats + Gear
            int nudWidthJewelsShoes = 160;
            int nudWidthInventory = 160;
            int nudWidthMagicUses = 160;
            int nudWidthMagicMax = 160;

            // Label minimum widths (forces alignment - longer labels will expand beyond this)
            int lblMinWidthLeft = 170;
            int lblMinWidthJewelsShoes = 120;
            int lblMinWidthInventory = 120;
            int lblMinWidthMagicUses = 90;   // "Uses:" is short
            int lblMinWidthMagicMax = 60;   // "Max:" is very short

            int columnGap = 260;   // increased a bit to give more breathing room with wider labels
            int leftX = 20;
            int rightX = leftX + 320;

            // Root grid for layout
            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            this.Content = rootGrid;

            // Buttons at bottom
            var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Left };
            Grid.SetRow(buttonPanel, 2);

            var btnOpen = new Button { Content = "Open .usr File", Margin = new Thickness(0, 0, 10, 0) };
            btnOpen.Click += BtnOpen_Click;

            var btnSave = new Button { Content = "Save Changes" };
            btnSave.Click += BtnSave_Click;

            buttonPanel.Children.Add(btnOpen);
            buttonPanel.Children.Add(btnSave);

            rootGrid.Children.Add(buttonPanel);

            // Scrollable content
            var scrollViewer = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            Grid.SetRow(scrollViewer, 1);

            // Main content grid with two columns
            var contentGrid = new Grid { Margin = new Thickness(12) };
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            contentGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            scrollViewer.Content = contentGrid;

            // Left column
            var leftStack = new StackPanel { Margin = new Thickness(0, 0, 40, 0) }; // Space between columns
            Grid.SetColumn(leftStack, 0);

            // Stats group
            var statsPanel = new StackPanel();
            leftStack.Children.Add(CreateGroup("Stats", statsPanel));

            nudGold = AddLabeledNum(statsPanel, "Gold Carried:", 0, 65535, lblMinWidthLeft, nudWidthLeft);
            nudBank = AddLabeledNum(statsPanel, "Account Balance:", 0, 65535, lblMinWidthLeft, nudWidthLeft);
            nudAlmas = AddLabeledNum(statsPanel, "Almas:", 0, 65535, lblMinWidthLeft, nudWidthLeft);
            nudLifeCur = AddLabeledNum(statsPanel, "Life Force (Current):", 0, 65535, lblMinWidthLeft, nudWidthLeft);
            nudLifeMax = AddLabeledNum(statsPanel, "Life Force (Max):", 0, 65535, lblMinWidthLeft, nudWidthLeft);
            nudShieldCur = AddLabeledNum(statsPanel, "Shield Power (Current):", 0, 65535, lblMinWidthLeft, nudWidthLeft);

            // Gear group
            var gearPanel = new StackPanel();
            leftStack.Children.Add(CreateGroup("Gear & Keys", gearPanel));

            nudSword = AddLabeledNum(gearPanel, "Sword (1–6):", 1, 6, lblMinWidthLeft, nudWidthLeft);
            nudShield = AddLabeledNum(gearPanel, "Shield (1–6):", 1, 6, lblMinWidthLeft, nudWidthLeft);
            nudShieldMax = AddLabeledNum(gearPanel, "Shield Power (Max):", 0, 65535, lblMinWidthLeft, nudWidthLeft);
            nudKeys = AddLabeledNum(gearPanel, "Keys:", 0, 255, lblMinWidthLeft, nudWidthLeft);
            nudLionKeys = AddLabeledNum(gearPanel, "Lion’s Head Keys:", 0, 255, lblMinWidthLeft, nudWidthLeft);

            chkCrestGlory = AddCheck(gearPanel, "Has Crest of Glory");
            chkHeroCrest = AddCheck(gearPanel, "Has Hero’s Crest");

            // Right column
            var rightStack = new StackPanel();
            Grid.SetColumn(rightStack, 1);

            // Items group
            var itemsPanel = new StackPanel();
            rightStack.Children.Add(CreateGroup("Items & Inventory", itemsPanel));

            nudJewels = AddLabeledNum(itemsPanel, "Jewels:", 0, 255, lblMinWidthJewelsShoes, nudWidthJewelsShoes);

            for (int i = 0; i < 5; i++)
            {
                var itemRow = new StackPanel { Orientation = Orientation.Horizontal };
                nudShoes[i] = AddLabeledNum(itemRow, $"Shoes/Cape {i + 1} (0–5):", 0, 5, lblMinWidthJewelsShoes, nudWidthJewelsShoes);
                var invContainer = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(columnGap - lblMinWidthJewelsShoes - nudWidthJewelsShoes, 0, 0, 0) };
                nudInv[i] = AddLabeledNum(invContainer, $"Inventory {i + 1} (0–8):", 0, 8, lblMinWidthInventory, nudWidthInventory);
                itemRow.Children.Add(invContainer);
                itemsPanel.Children.Add(itemRow);
            }

            // Magic group
            var magicPanel = new StackPanel();
            rightStack.Children.Add(CreateGroup("Magic Slots (7)", magicPanel));

            for (int i = 0; i < 7; i++)
            {
                var magicRow = new Grid();
                magicRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                magicRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                magicRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                chkMagicActive[i] = new CheckBox { Content = $"Slot {i + 1} Active:", Margin = new Thickness(0, 0, LabelToControlGap, 0) };
                Grid.SetColumn(chkMagicActive[i], 0);

                var usesContainer = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(100, 0, 0, 0) }; // Approximate check width
                nudMagicUses[i] = AddLabeledNum(usesContainer, "Uses:", 0, 255, lblMinWidthMagicUses, nudWidthMagicUses);
                Grid.SetColumn(usesContainer, 1);

                var maxContainer = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(columnGap - lblMinWidthMagicUses - nudWidthMagicUses, 0, 0, 0) };
                nudMagicMax[i] = AddLabeledNum(maxContainer, "Max:", 0, 255, lblMinWidthMagicMax, nudWidthMagicMax);
                Grid.SetColumn(maxContainer, 2);

                magicRow.Children.Add(chkMagicActive[i]);
                magicRow.Children.Add(usesContainer);
                magicRow.Children.Add(maxContainer);

                magicPanel.Children.Add(magicRow);
            }

            contentGrid.Children.Add(leftStack);
            contentGrid.Children.Add(rightStack);
            rootGrid.Children.Add(scrollViewer);
        }

        private FrameworkElement CreateGroup(string text, StackPanel contentPanel)
        {
            var border = new Border
            {
                BorderBrush = new SolidColorBrush(Colors.DarkBlue),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 12, 0, 0)
            };

            var groupStack = new StackPanel();
            var header = new TextBlock
            {
                Text = text,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = new SolidColorBrush(Colors.DarkBlue),
                Margin = new Thickness(0, 0, 0, 10)
            };
            groupStack.Children.Add(header);
            groupStack.Children.Add(contentPanel);
            border.Child = groupStack;

            return border;
        }

        private NumberBox AddLabeledNum(Panel parent, string labelText, double min, double max, int labelWidth, int nudWidth)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };

            var lbl = new TextBlock
            {
                Text = labelText,
                Width = labelWidth,
                TextWrapping = TextWrapping.NoWrap,
                VerticalAlignment = VerticalAlignment.Center
            };

            var nud = new NumberBox
            {
                Minimum = min,
                Maximum = max,
                Value = 0,
                Width = nudWidth,
                SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                SmallChange = (max > 1000) ? 100 : 1,
                NumberFormatter = new Windows.Globalization.NumberFormatting.DecimalFormatter { FractionDigits = 0 }
            };

            row.Children.Add(lbl);
            row.Children.Add(nud);
            parent.Children.Add(row);
            return nud;
        }

        private CheckBox AddCheck(StackPanel parent, string text)
        {
            var chk = new CheckBox
            {
                Content = text,
                Margin = new Thickness(0, 2, 0, 2)
            };
            parent.Children.Add(chk);
            return chk;
        }

        private async void BtnOpen_Click(object sender, RoutedEventArgs e)
        {
            var picker = new FileOpenPicker();
            //picker.FileTypeFilter.Add("*"); 
            picker.FileTypeFilter.Add(".usr");
            

            var hwnd = WindowNative.GetWindowHandle(this);
            InitializeWithWindow.Initialize(picker, hwnd);

            StorageFile file = await picker.PickSingleFileAsync();
            if (file == null) return;

            filePath = file.Path;
            try
            {
                using (var stream = await file.OpenStreamForReadAsync())
                {
                    if (stream.Length != 256) throw new Exception("File must be exactly 256 bytes.");
                    stream.Read(saveData, 0, 256);
                }
                LoadToControls();
            }
            catch (Exception ex)
            {
                ContentDialog dialog = new ContentDialog { Title = "Error", Content = $"Error: {ex.Message}", CloseButtonText = "OK", XamlRoot = this.Content.XamlRoot };
                await dialog.ShowAsync();
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(filePath))
            {
                ContentDialog dialog = new ContentDialog { Title = "Warning", Content = "No file loaded.", CloseButtonText = "OK", XamlRoot = this.Content.XamlRoot };
                await dialog.ShowAsync();
                return;
            }
            try
            {
                SaveFromControls();
                var file = await StorageFile.GetFileFromPathAsync(filePath);
                using (var stream = await file.OpenStreamForWriteAsync())
                {
                    stream.SetLength(0);
                    stream.Write(saveData, 0, 256);
                }
                ContentDialog successDialog = new ContentDialog { Title = "Success", Content = "Saved successfully.", CloseButtonText = "OK", XamlRoot = this.Content.XamlRoot };
                await successDialog.ShowAsync();
            }
            catch (Exception ex)
            {
                ContentDialog dialog = new ContentDialog { Title = "Error", Content = $"Error: {ex.Message}", CloseButtonText = "OK", XamlRoot = this.Content.XamlRoot };
                await dialog.ShowAsync();
            }
        }

        private void LoadToControls()
        {
            nudGold.Value = BitConverter.ToUInt16(saveData, 134);
            nudBank.Value = BitConverter.ToUInt16(saveData, 137);
            nudAlmas.Value = BitConverter.ToUInt16(saveData, 139);
            nudLifeCur.Value = BitConverter.ToUInt16(saveData, 144);
            nudLifeMax.Value = BitConverter.ToUInt16(saveData, 178);
            nudShieldCur.Value = BitConverter.ToUInt16(saveData, 148);
            nudShieldMax.Value = BitConverter.ToUInt16(saveData, 150);

            nudSword.Value = saveData[146];
            nudShield.Value = saveData[147];
            nudKeys.Value = saveData[152];
            nudLionKeys.Value = saveData[153];
            nudJewels.Value = saveData[160];

            for (int i = 0; i < 5; i++)
            {
                nudShoes[i].Value = saveData[161 + i];
                nudInv[i].Value = saveData[166 + i];
            }

            chkCrestGlory.IsChecked = saveData[155] == 255;
            chkHeroCrest.IsChecked = saveData[156] == 255;

            for (int i = 0; i < 7; i++)
            {
                nudMagicUses[i].Value = saveData[171 + i];
                nudMagicMax[i].Value = saveData[180 + i];
                chkMagicActive[i].IsChecked = saveData[187 + i] == 255;
            }
        }

        private void SaveFromControls()
        {
            BitConverter.GetBytes((ushort)nudGold.Value).CopyTo(saveData, 134);
            BitConverter.GetBytes((ushort)nudBank.Value).CopyTo(saveData, 137);
            BitConverter.GetBytes((ushort)nudAlmas.Value).CopyTo(saveData, 139);
            BitConverter.GetBytes((ushort)nudLifeCur.Value).CopyTo(saveData, 144);
            BitConverter.GetBytes((ushort)nudLifeMax.Value).CopyTo(saveData, 178);
            BitConverter.GetBytes((ushort)nudShieldCur.Value).CopyTo(saveData, 148);
            BitConverter.GetBytes((ushort)nudShieldMax.Value).CopyTo(saveData, 150);

            saveData[146] = (byte)nudSword.Value;
            saveData[147] = (byte)nudShield.Value;
            saveData[152] = (byte)nudKeys.Value;
            saveData[153] = (byte)nudLionKeys.Value;
            saveData[160] = (byte)nudJewels.Value;

            for (int i = 0; i < 5; i++)
            {
                saveData[161 + i] = (byte)nudShoes[i].Value;
                saveData[166 + i] = (byte)nudInv[i].Value;
            }

            saveData[155] = (byte)(chkCrestGlory.IsChecked == true ? 255 : 0);
            saveData[156] = (byte)(chkHeroCrest.IsChecked == true ? 255 : 0);

            for (int i = 0; i < 7; i++)
            {
                saveData[171 + i] = (byte)nudMagicUses[i].Value;
                saveData[180 + i] = (byte)nudMagicMax[i].Value;
                saveData[187 + i] = (byte)(chkMagicActive[i].IsChecked == true ? 255 : 0);
            }
        }
    }
}