using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace IconFinder
{
    public partial class MainForm : Form
    {
        private TextBox searchTextBox = null!;
        private ListView iconListView = null!;
        private Button loadButton = null!;
        private ProgressBar progressBar = null!;
        private Label statusLabel = null!;
        private MenuStrip menuStrip = null!;
        private StatusStrip statusStrip = null!;
        private ToolStripStatusLabel statusStripLabel = null!;
        private ToolStripProgressBar statusStripProgressBar = null!;
        private ToolStripMenuItem optionsMenu = null!;
        private ToolStripMenuItem searchCommonFilesMenuItem = null!;
        private ToolStripMenuItem searchWindowsFilesMenuItem = null!;
        private ToolStripMenuItem searchProgramFilesMenuItem = null!;
        private ToolStripMenuItem searchCustomPathMenuItem = null!;
        private List<IconInfo> allIcons = new List<IconInfo>();
        private List<string> commonPaths = new List<string>();
        private List<string> customSearchPaths = new List<string>();
        private CancellationTokenSource? cancellationTokenSource;
        private readonly object iconsLock = new object();
        private readonly Queue<IconInfo> pendingIcons = new Queue<IconInfo>();
        private readonly object pendingIconsLock = new object();
        private System.Windows.Forms.Timer? updateTimer;

        public MainForm()
        {
            InitializeComponent();
            InitializeCommonPaths();
        }

        private void InitializeComponent()
        {
            this.Text = "Icon Finder";
            this.Size = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            // Menu Strip
            menuStrip = new MenuStrip();
            optionsMenu = new ToolStripMenuItem("Options");
            
            searchCommonFilesMenuItem = new ToolStripMenuItem("Search Common Files")
            {
                Checked = true,
                CheckOnClick = true
            };
            
            searchWindowsFilesMenuItem = new ToolStripMenuItem("Search Windows Files")
            {
                CheckOnClick = true
            };
            
            searchProgramFilesMenuItem = new ToolStripMenuItem("Search Program Files")
            {
                CheckOnClick = true
            };
            
            searchCustomPathMenuItem = new ToolStripMenuItem("Search Custom Path...")
            {
                CheckOnClick = true
            };
            searchCustomPathMenuItem.Click += SearchCustomPathMenuItem_Click;
            
            optionsMenu.DropDownItems.Add(searchCommonFilesMenuItem);
            optionsMenu.DropDownItems.Add(searchWindowsFilesMenuItem);
            optionsMenu.DropDownItems.Add(searchProgramFilesMenuItem);
            optionsMenu.DropDownItems.Add(new ToolStripSeparator());
            optionsMenu.DropDownItems.Add(searchCustomPathMenuItem);
            
            menuStrip.Items.Add(optionsMenu);
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);

            // Calculate Y position accounting for menu strip
            int menuStripHeight = menuStrip.Height;
            int topOffset = menuStripHeight + 5;

            // Load Button (left of search bar)
            loadButton = new Button
            {
                Text = "Load",
                Location = new Point(10, topOffset),
                Size = new Size(75, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            loadButton.Click += LoadButton_Click;
            this.Controls.Add(loadButton);

            // Search Label
            var searchLabel = new Label
            {
                Text = "Filter:",
                Location = new Point(95, topOffset + 2),
                Size = new Size(45, 20),
                BackColor = Color.Transparent
            };
            this.Controls.Add(searchLabel);

            // Search TextBox (filter - live search)
            searchTextBox = new TextBox
            {
                Location = new Point(145, topOffset),
                Size = new Size(730, 23),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            searchTextBox.TextChanged += SearchTextBox_TextChanged;
            this.Controls.Add(searchTextBox);

            // Progress Bar (positioned below load button and filter)
            progressBar = new ProgressBar
            {
                Location = new Point(10, topOffset + 30),
                Size = new Size(860, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Style = ProgressBarStyle.Continuous
            };
            this.Controls.Add(progressBar);

            // Status Label (positioned below progress bar)
            statusLabel = new Label
            {
                Text = "Ready",
                Location = new Point(10, topOffset + 55),
                Size = new Size(860, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            this.Controls.Add(statusLabel);

            // Icon ListView (positioned below status label)
            iconListView = new ListView
            {
                Location = new Point(10, topOffset + 80),
                Size = new Size(960, 500),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                View = View.LargeIcon,
                LargeImageList = new ImageList { ImageSize = new Size(32, 32) },
                FullRowSelect = false,
                MultiSelect = false
            };
            iconListView.MouseDoubleClick += IconListView_MouseDoubleClick;
            iconListView.KeyDown += IconListView_KeyDown;
            iconListView.ContextMenuStrip = CreateContextMenu();
            this.Controls.Add(iconListView);

            // Status Strip
            statusStrip = new StatusStrip();
            statusStripLabel = new ToolStripStatusLabel("Ready");
            statusStripProgressBar = new ToolStripProgressBar
            {
                Style = ProgressBarStyle.Continuous,
                Visible = false
            };
            statusStrip.Items.Add(statusStripLabel);
            statusStrip.Items.Add(statusStripProgressBar);
            this.Controls.Add(statusStrip);

            // Setup timer for batched UI updates
            updateTimer = new System.Windows.Forms.Timer
            {
                Interval = 50 // Update UI every 50ms
            };
            updateTimer.Tick += UpdateTimer_Tick;
        }


        private void InitializeCommonPaths()
        {
            var sysFolder = Environment.GetFolderPath(Environment.SpecialFolder.System);
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            commonPaths.AddRange(new[]
            {
                Path.Combine(sysFolder, "shell32.dll"),
                Path.Combine(sysFolder, "imageres.dll"),
                Path.Combine(sysFolder, "mmcndmgr.dll"),
                Path.Combine(sysFolder, "moricons.dll"),
                Path.Combine(sysFolder, "pifmgr.dll"),
                Path.Combine(sysFolder, "setupapi.dll"),
                Path.Combine(sysFolder, "wmploc.dll"),
                Path.Combine(sysFolder, "compstui.dll"),
                Path.Combine(sysFolder, "ieframe.dll"),
                Path.Combine(sysFolder, "netshell.dll"),
                Path.Combine(sysFolder, "wiashext.dll"),
                Path.Combine(sysFolder, "accessibilitycpl.dll"),
                Path.Combine(sysFolder, "appwiz.cpl"),
                Path.Combine(sysFolder, "bthprops.cpl"),
                Path.Combine(sysFolder, "desk.cpl"),
                Path.Combine(sysFolder, "inetcpl.cpl"),
                Path.Combine(sysFolder, "intl.cpl"),
                Path.Combine(sysFolder, "joy.cpl"),
                Path.Combine(sysFolder, "main.cpl"),
                Path.Combine(sysFolder, "mmsys.cpl"),
                Path.Combine(sysFolder, "ncpa.cpl"),
                Path.Combine(sysFolder, "powercfg.cpl"),
                Path.Combine(sysFolder, "sysdm.cpl"),
                Path.Combine(sysFolder, "telephon.cpl"),
                Path.Combine(sysFolder, "timedate.cpl"),
                Path.Combine(sysFolder, "wscui.cpl"),
                Path.Combine(sysFolder, "System32", "notepad.exe"),
                Path.Combine(sysFolder, "System32", "calc.exe"),
                Path.Combine(sysFolder, "System32", "mspaint.exe"),
                Path.Combine(sysFolder, "System32", "cmd.exe"),
                Path.Combine(sysFolder, "System32", "explorer.exe"),
                Path.Combine(sysFolder, "System32", "taskmgr.exe"),
                Path.Combine(sysFolder, "System32", "control.exe"),
                Path.Combine(sysFolder, "System32", "regedit.exe"),
                Path.Combine(sysFolder, "System32", "msconfig.exe"),
                Path.Combine(sysFolder, "System32", "dxdiag.exe"),
                Path.Combine(sysFolder, "System32", "osk.exe"),
                Path.Combine(sysFolder, "System32", "magnify.exe"),
                Path.Combine(sysFolder, "System32", "narrator.exe"),
                Path.Combine(programFiles, "Windows NT", "Accessories", "wordpad.exe"),
                Path.Combine(programFiles, "Windows NT", "Accessories", "mspaint.exe"),
                Path.Combine(programFiles, "Windows NT", "Accessories", "notepad.exe"),
            });

            // Add common Program Files paths
            // var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            
            // if (Directory.Exists(programFiles))
            // {
            //     AddExecutablesFromDirectory(programFiles, commonPaths, 2);
            // }
            // if (Directory.Exists(programFilesX86))
            // {
            //     AddExecutablesFromDirectory(programFilesX86, commonPaths, 2);
            // }
        }

        private void AddExecutablesFromDirectory(string directory, List<string> list, int maxDepth)
        {
            if (maxDepth <= 0) return;

            try
            {
                var exes = Directory.GetFiles(directory, "*.exe", SearchOption.TopDirectoryOnly);
                list.AddRange(exes.Take(50)); // Limit to avoid too many files

                if (maxDepth > 1)
                {
                    var dirs = Directory.GetDirectories(directory);
                    foreach (var dir in dirs.Take(20)) // Limit subdirectories
                    {
                        AddExecutablesFromDirectory(dir, list, maxDepth - 1);
                    }
                }
            }
            catch { }
        }

        private async void LoadButton_Click(object? sender, EventArgs e)
        {
            // If load is in progress, cancel it
            if (cancellationTokenSource != null && !cancellationTokenSource.Token.IsCancellationRequested)
            {
                cancellationTokenSource.Cancel();
                return;
            }

            var filesToScan = new List<string>();

            // Add common files if option is checked
            if (searchCommonFilesMenuItem.Checked)
            {
                var existingFiles = commonPaths.Where(p => File.Exists(p)).ToList();
                filesToScan.AddRange(existingFiles);
            }

            // Add Windows system files if option is checked
            if (searchWindowsFilesMenuItem.Checked)
            {
                var systemFolder = Environment.GetFolderPath(Environment.SpecialFolder.System);
                if (Directory.Exists(systemFolder))
                {
                    filesToScan.AddRange(GetExecutableFilesRecursive(systemFolder));
                }
            }

            // Add Program Files if option is checked
            if (searchProgramFilesMenuItem.Checked)
            {
                var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                
                if (Directory.Exists(programFiles))
                {
                    filesToScan.AddRange(GetExecutableFilesRecursive(programFiles));
                }
                if (Directory.Exists(programFilesX86))
                {
                    filesToScan.AddRange(GetExecutableFilesRecursive(programFilesX86));
                }
            }

            // Add custom paths if option is checked
            if (searchCustomPathMenuItem.Checked && customSearchPaths.Count > 0)
            {
                foreach (var customPath in customSearchPaths)
                {
                    if (Directory.Exists(customPath))
                    {
                        filesToScan.AddRange(GetExecutableFilesRecursive(customPath));
                    }
                    else if (File.Exists(customPath))
                    {
                        filesToScan.Add(customPath);
                    }
                }
            }

            if (filesToScan.Count == 0)
            {
                MessageBox.Show("No files to scan. Please enable at least one search option.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            await ScanFilesAsync(filesToScan.ToArray());
        }

        private List<string> GetExecutableFilesRecursive(string directory)
        {
            var files = new List<string>();
            try
            {
                files.AddRange(Directory.GetFiles(directory, "*.exe", SearchOption.AllDirectories));
                files.AddRange(Directory.GetFiles(directory, "*.dll", SearchOption.AllDirectories));
            }
            catch { }
            return files;
        }

        private void SearchCustomPathMenuItem_Click(object? sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select a folder to search for icons";
                dialog.ShowNewFolderButton = false;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    if (!customSearchPaths.Contains(dialog.SelectedPath))
                    {
                        customSearchPaths.Add(dialog.SelectedPath);
                        searchCustomPathMenuItem.Text = $"Search Custom Path ({customSearchPaths.Count})";
                    }
                }
            }
        }

        private async Task ScanFilesAsync(string[] filePaths)
        {
            // Cancel any existing scan
            cancellationTokenSource?.Cancel();
            cancellationTokenSource = new CancellationTokenSource();
            var cancellationToken = cancellationTokenSource.Token;

            // Clear pending icons queue
            lock (pendingIconsLock)
            {
                pendingIcons.Clear();
            }

            // Update UI on UI thread
            if (InvokeRequired)
            {
                Invoke(new Action(() =>
                {
                    loadButton.Enabled = false;
                    loadButton.Text = "Cancel";
                    allIcons.Clear();
                    iconListView.SuspendLayout();
                    iconListView.Items.Clear();
                    iconListView.LargeImageList?.Images.Clear();
                    iconListView.ResumeLayout();
                    progressBar.Value = 0;
                    progressBar.Maximum = filePaths.Length;
                    statusLabel.Text = $"Scanning {filePaths.Length} files...";
                if (statusStripProgressBar != null)
                {
                    statusStripProgressBar.Visible = true;
                    statusStripProgressBar.Value = 0;
                    statusStripProgressBar.Maximum = 100;
                    statusStripLabel.Text = $"Scanning {filePaths.Length} files...";
                }
                    updateTimer?.Start();
                }));
            }
            else
            {
                loadButton.Enabled = false;
                loadButton.Text = "Cancel";
                allIcons.Clear();
                iconListView.SuspendLayout();
                iconListView.Items.Clear();
                iconListView.LargeImageList?.Images.Clear();
                iconListView.ResumeLayout();
                progressBar.Value = 0;
                progressBar.Maximum = filePaths.Length;
                statusLabel.Text = $"Scanning {filePaths.Length} files...";
                updateTimer?.Start();
            }

            int lastProgressUpdate = 0;
            DateTime lastProgressTime = DateTime.Now;

            try
            {
                int processed = 0;

                await Task.Run(() =>
                {
                    foreach (var filePath in filePaths)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        try
                        {
                            var icons = IconExtractor.ExtractIcons(filePath);
                            
                            // Queue icons for batched UI update
                            foreach (var iconInfo in icons)
                            {
                                if (cancellationToken.IsCancellationRequested)
                                    break;

                                if (iconInfo.Icon != null)
                                {
                                    lock (iconsLock)
                                    {
                                        allIcons.Add(iconInfo);
                                    }

                                    lock (pendingIconsLock)
                                    {
                                        pendingIcons.Enqueue(iconInfo);
                                    }
                                }
                            }
                        }
                        catch { }

                        processed++;
                        
                        // Throttle progress updates (every 100ms or every 10 files)
                        var now = DateTime.Now;
                        if (processed - lastProgressUpdate >= 10 || (now - lastProgressTime).TotalMilliseconds >= 100)
                        {
                            var currentProcessed = processed;
                            var currentCount = allIcons.Count;
                            lastProgressUpdate = processed;
                            lastProgressTime = now;

                            BeginInvoke(new Action(() =>
                            {
                                if (!cancellationToken.IsCancellationRequested)
                                {
                                    progressBar.Value = Math.Min(currentProcessed, filePaths.Length);
                                    statusLabel.Text = $"Scanned {currentProcessed}/{filePaths.Length} files - Found {currentCount} icons";
                                    if (statusStripProgressBar != null)
                                    {
                                        statusStripProgressBar.Value = Math.Min(currentProcessed * 100 / filePaths.Length, 100);
                                        statusStripLabel.Text = $"Scanned {currentProcessed}/{filePaths.Length} files - Found {currentCount} icons";
                                    }
                                }
                            }));
                        }
                    }
                }, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Scan was cancelled
            }

            // Process any remaining pending icons - process ALL remaining icons
            while (true)
            {
                lock (pendingIconsLock)
                {
                    if (pendingIcons.Count == 0)
                        break;
                }
                ProcessPendingIcons();
                await Task.Delay(10); // Small delay to allow UI to update
            }

            // Finalize UI update on UI thread
            if (InvokeRequired)
            {
                Invoke(new Action(() =>
                {
                    updateTimer?.Stop();
                    loadButton.Enabled = true;
                    loadButton.Text = "Load";
                    statusLabel.Text = cancellationToken.IsCancellationRequested 
                        ? $"Cancelled - {allIcons.Count} icons loaded" 
                        : $"Ready - {allIcons.Count} icons loaded";
                    progressBar.Value = 0;
                    if (statusStripProgressBar != null)
                    {
                        statusStripProgressBar.Visible = false;
                        statusStripLabel.Text = cancellationToken.IsCancellationRequested 
                            ? $"Cancelled - {allIcons.Count} icons loaded" 
                            : $"Ready - {allIcons.Count} icons loaded";
                    }
                }));
            }
            else
            {
                updateTimer?.Stop();
                loadButton.Enabled = true;
                loadButton.Text = "Load";
                statusLabel.Text = cancellationToken.IsCancellationRequested 
                    ? $"Cancelled - {allIcons.Count} icons loaded" 
                    : $"Ready - {allIcons.Count} icons loaded";
                progressBar.Value = 0;
            }
        }

        private void UpdateTimer_Tick(object? sender, EventArgs e)
        {
            ProcessPendingIcons();
        }

        private void ProcessPendingIcons()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ProcessPendingIcons));
                return;
            }

            List<IconInfo> iconsToAdd;
            lock (pendingIconsLock)
            {
                if (pendingIcons.Count == 0)
                    return;

                iconsToAdd = new List<IconInfo>();
                while (pendingIcons.Count > 0 && iconsToAdd.Count < 100) // Process up to 100 at a time
                {
                    iconsToAdd.Add(pendingIcons.Dequeue());
                }
            }

            if (iconsToAdd.Count > 0 && iconListView.LargeImageList != null)
            {
                iconListView.SuspendLayout();
                foreach (var iconInfo in iconsToAdd)
                {
                    if (iconInfo.Icon != null)
                    {
                        iconListView.LargeImageList.Images.Add(iconInfo.Icon);
                        var item = new ListViewItem($"{iconInfo.FileName} ({iconInfo.Index})")
                        {
                            ImageIndex = iconListView.LargeImageList.Images.Count - 1,
                            Tag = iconInfo
                        };
                        item.ToolTipText = iconInfo.IconPath;
                        iconListView.Items.Add(item);
                    }
                }
                iconListView.ResumeLayout();
            }
        }

        private void DisplayIcons(List<IconInfo> icons)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => DisplayIcons(icons)));
                return;
            }

            iconListView.Items.Clear();
            iconListView.LargeImageList?.Images.Clear();

            int imageIndex = 0;
            lock (iconsLock)
            {
                foreach (var iconInfo in icons)
                {
                    if (iconInfo.Icon != null && iconListView.LargeImageList != null)
                    {
                        iconListView.LargeImageList.Images.Add(iconInfo.Icon);
                        var item = new ListViewItem($"{iconInfo.FileName} ({iconInfo.Index})")
                        {
                            ImageIndex = imageIndex++,
                            Tag = iconInfo
                        };
                        item.ToolTipText = iconInfo.IconPath;
                        iconListView.Items.Add(item);
                    }
                }
            }
        }

        private void SearchTextBox_TextChanged(object? sender, EventArgs e)
        {
            PerformFilter();
        }

        private void PerformFilter()
        {
            var filterText = searchTextBox.Text.ToLower().Trim();
            
            List<IconInfo> iconsToDisplay;
            lock (iconsLock)
            {
                if (string.IsNullOrWhiteSpace(filterText))
                {
                    iconsToDisplay = new List<IconInfo>(allIcons);
                }
                else
                {
                    // Split filter text by spaces to allow multiple search terms
                    var searchTerms = filterText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    
                    iconsToDisplay = allIcons.Where(icon =>
                    {
                        // Check if ALL search terms match (AND logic)
                        return searchTerms.All(term =>
                        {
                            // Try to match as icon index number
                            if (int.TryParse(term, out int index) && icon.Index == index)
                                return true;
                            
                            // Match against various fields
                            return icon.FileName.ToLower().Contains(term) ||
                                   icon.FilePath.ToLower().Contains(term) ||
                                   icon.IconPath.ToLower().Contains(term) ||
                                   Path.GetFileNameWithoutExtension(icon.FileName).ToLower().Contains(term) ||
                                   Path.GetDirectoryName(icon.FilePath)?.ToLower().Contains(term) == true;
                        });
                    }).ToList();
                }
            }

            DisplayIcons(iconsToDisplay);
        }

        private void IconListView_MouseDoubleClick(object? sender, MouseEventArgs e)
        {
            CopySelectedIconPath();
        }

        private void IconListView_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || (e.KeyCode == Keys.C && e.Control))
            {
                CopySelectedIconPath();
            }
        }

        private void CopySelectedIconPath()
        {
            if (iconListView.SelectedItems.Count > 0)
            {
                var item = iconListView.SelectedItems[0];
                if (item?.Tag is IconInfo iconInfo)
                {
                    Clipboard.SetText(iconInfo.IconPath);
                    statusLabel.Text = $"Copied: {iconInfo.IconPath}";
                }
            }
        }

        private ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip();
            var copyItem = new ToolStripMenuItem("Copy Icon Path");
            copyItem.Click += (s, e) => CopySelectedIconPath();
            menu.Items.Add(copyItem);
            return menu;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Cancel any ongoing scan
            cancellationTokenSource?.Cancel();
            
            // Stop update timer
            updateTimer?.Stop();
            updateTimer?.Dispose();
            
            // Clean up icons
            lock (iconsLock)
            {
                foreach (var iconInfo in allIcons)
                {
                    iconInfo.Icon?.Dispose();
                }
            }
            base.OnFormClosing(e);
        }
    }
}
