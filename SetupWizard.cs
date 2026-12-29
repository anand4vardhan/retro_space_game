using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Space Impact 1108 Setup")]
[assembly: AssemblyDescription("Single-File Installer for Space Impact 1108 (Vertical 3D Deep-Space Campaign)")]
[assembly: AssemblyProduct("Space Impact 1108")]
[assembly: AssemblyCompany("Space Impact 1108 Indie")]
[assembly: AssemblyCopyright("Copyright (c) 2026")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
[assembly: ComVisible(false)]

namespace SpaceImpactSetup
{
    static class Program
    {
        public const string AppName = "Space Impact 1108";
        public const string AppVersion = "2.0.0";
        public const string Publisher = "Space Impact 1108 Indie";
        public const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SpaceImpact1108";
        public const string ResourceName = "SpaceImpactPayload.zip";

        public static string DefaultInstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs",
                    "SpaceImpact1108"
                );
            }
        }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool silent = false;
            bool uninstall = false;
            foreach (string a in args)
            {
                string low = a.ToLowerInvariant();
                if (low == "/s" || low == "--silent" || low == "/quiet") silent = true;
                if (low == "/uninstall" || low == "--uninstall") uninstall = true;
            }

            if (uninstall)
            {
                return PerformUninstall(!silent);
            }

            if (silent)
            {
                try
                {
                    InstallEngine.Install(DefaultInstallDir, true, true, null);
                    return 0;
                }
                catch
                {
                    return 1;
                }
            }

            Application.Run(new SetupForm());
            return 0;
        }

        static int PerformUninstall(bool showDialog)
        {
            try
            {
                string dir = DefaultInstallDir;
                using (var key = Registry.CurrentUser.OpenSubKey(UninstallRegKey))
                {
                    if (key != null)
                    {
                        var val = key.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(val)) dir = val;
                    }
                }

                // Remove shortcuts
                string deskLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");
                if (File.Exists(deskLnk)) File.Delete(deskLnk);

                string startLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk");
                if (File.Exists(startLnk)) File.Delete(startLnk);

                // Remove uninstall registry entry
                Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false);

                // Remove installed folder safely (only if path ends with SpaceImpact1108)
                string full = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar);
                if (Directory.Exists(full) && full.EndsWith("SpaceImpact1108", StringComparison.OrdinalIgnoreCase))
                {
                    Directory.Delete(full, true);
                }

                if (showDialog)
                {
                    MessageBox.Show(AppName + " has been uninstalled cleanly.", AppName + " Setup",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (showDialog)
                {
                    MessageBox.Show("Uninstall encountered an error:\n" + ex.Message, AppName + " Setup",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return 1;
            }
        }
    }

    static class InstallEngine
    {
        public static void Install(string installDir, bool createDesktop, bool createStartMenu, Action<int, string> onProgress)
        {
            Action<int, string> report = (pct, msg) => { if (onProgress != null) onProgress(pct, msg); };
            report(10, "Preparing install directory…");

            string targetRoot = Path.GetFullPath(installDir);
            Directory.CreateDirectory(targetRoot);

            report(25, "Extracting bundled game files…");
            var asm = Assembly.GetExecutingAssembly();
            using (Stream resStream = asm.GetManifestResourceStream(Program.ResourceName))
            {
                if (resStream == null)
                    throw new InvalidOperationException("Embedded game payload not found inside installer.");

                using (var archive = new ZipArchive(resStream, ZipArchiveMode.Read))
                {
                    int total = Math.Max(1, archive.Entries.Count);
                    int done = 0;
                    string rootPrefix = targetRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

                    foreach (var entry in archive.Entries)
                    {
                        string destPath = Path.GetFullPath(Path.Combine(targetRoot, entry.FullName));
                        // Zip-slip path traversal guard
                        if (!destPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(destPath, targetRoot, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidDataException("Blocked unsafe path in archive: " + entry.FullName);
                        }

                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(destPath);
                        }
                        else
                        {
                            string parent = Path.GetDirectoryName(destPath);
                            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                            using (var src = entry.Open())
                            using (var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                            {
                                src.CopyTo(dst);
                            }
                        }

                        done++;
                        report(25 + (int)(50.0 * done / total), "Installing " + entry.FullName + "…");
                    }
                }
            }

            string exePath = Path.Combine(targetRoot, "SpaceImpact1108.exe");
            string uninstScript = Path.Combine(targetRoot, "Uninstall-SpaceImpact1108.bat");
            File.WriteAllText(uninstScript,
                "@echo off\r\n" +
                "title Uninstall Space Impact 1108\r\n" +
                "del /q \"%USERPROFILE%\\Desktop\\Space Impact 1108.lnk\" 2>nul\r\n" +
                "del /q \"%APPDATA%\\Microsoft\\Windows\\Start Menu\\Programs\\Space Impact 1108.lnk\" 2>nul\r\n" +
                "reg delete \"HKCU\\" + Program.UninstallRegKey + "\" /f >nul 2>&1\r\n" +
                "cd /d \"%TEMP%\"\r\n" +
                "rmdir /s /q \"" + targetRoot + "\"\r\n" +
                "echo Space Impact 1108 uninstalled.\r\n" +
                "pause\r\n"
            );

            report(82, "Creating shortcuts…");
            if (createDesktop)
            {
                string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desk, Program.AppName + ".lnk"), exePath, targetRoot);
            }
            if (createStartMenu)
            {
                string start = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                CreateShortcut(Path.Combine(start, Program.AppName + ".lnk"), exePath, targetRoot);
            }

            report(92, "Registering in Windows Installed Apps…");
            using (var key = Registry.CurrentUser.CreateSubKey(Program.UninstallRegKey))
            {
                if (key != null)
                {
                    key.SetValue("DisplayName", Program.AppName);
                    key.SetValue("DisplayVersion", Program.AppVersion);
                    key.SetValue("Publisher", Program.Publisher);
                    key.SetValue("InstallLocation", targetRoot);
                    key.SetValue("DisplayIcon", exePath + ",0");
                    key.SetValue("UninstallString", "\"" + uninstScript + "\"");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    key.SetValue("EstimatedSize", 512, RegistryValueKind.DWord);
                }
            }

            report(100, "Installation complete!");
        }

        static void CreateShortcut(string lnkPath, string targetExe, string workDir)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Play Space Impact 1108 — Vertical 3D Deep-Space Campaign" });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }
    }

    class SetupForm : Form
    {
        private TextBox txtPath;
        private CheckBox chkDesktop;
        private CheckBox chkStartMenu;
        private CheckBox chkLaunch;
        private ProgressBar progress;
        private Label lblStatus;
        private Button btnInstall;
        private Button btnBrowse;
        private bool finished = false;

        public SetupForm()
        {
            Text = Program.AppName + " — Setup";
            ClientSize = new Size(520, 380);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(6, 9, 20);
            ForeColor = Color.FromArgb(236, 244, 255);
            Font = new Font("Segoe UI", 9.5f);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var banner = new Panel { Dock = DockStyle.Top, Height = 86, BackColor = Color.FromArgb(10, 15, 34) };
            banner.Paint += (s, e) =>
            {
                using (var br = new LinearGradientBrush(banner.ClientRectangle,
                    Color.FromArgb(8, 13, 34), Color.FromArgb(28, 14, 52), LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillRectangle(br, banner.ClientRectangle);
                }
                using (var pen = new Pen(Color.FromArgb(56, 246, 255), 1.5f))
                {
                    e.Graphics.DrawLine(pen, 0, banner.Height - 1, banner.Width, banner.Height - 1);
                }
            };
            var lblTitle = new Label
            {
                Text = "SPACE IMPACT 1108",
                Font = new Font("Consolas", 19f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 246, 255),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(22, 18)
            };
            var lblSub = new Label
            {
                Text = "Single-File Installer  •  15-Level Vertical 3D Campaign  •  v" + Program.AppVersion,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(196, 214, 242),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(24, 54)
            };
            banner.Controls.Add(lblTitle);
            banner.Controls.Add(lblSub);
            Controls.Add(banner);

            var lblDir = new Label
            {
                Text = "Install folder (no Administrator rights required):",
                Location = new Point(24, 108),
                AutoSize = true,
                ForeColor = Color.FromArgb(200, 216, 240)
            };
            txtPath = new TextBox
            {
                Text = Program.DefaultInstallDir,
                Location = new Point(24, 132),
                Width = 382,
                BackColor = Color.FromArgb(16, 22, 44),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            btnBrowse = new Button
            {
                Text = "Browse…",
                Location = new Point(414, 130),
                Size = new Size(82, 27),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(22, 32, 62),
                ForeColor = Color.White
            };
            btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(80, 120, 180);
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { SelectedPath = txtPath.Text })
                {
                    if (fbd.ShowDialog(this) == DialogResult.OK)
                    {
                        string chosen = fbd.SelectedPath;
                        if (!chosen.EndsWith("SpaceImpact1108", StringComparison.OrdinalIgnoreCase))
                            chosen = Path.Combine(chosen, "SpaceImpact1108");
                        txtPath.Text = chosen;
                    }
                }
            };

            chkDesktop = new CheckBox
            {
                Text = "Create Desktop shortcut",
                Checked = true,
                Location = new Point(26, 174),
                AutoSize = true,
                ForeColor = Color.White
            };
            chkStartMenu = new CheckBox
            {
                Text = "Create Start Menu shortcut",
                Checked = true,
                Location = new Point(26, 200),
                AutoSize = true,
                ForeColor = Color.White
            };
            chkLaunch = new CheckBox
            {
                Text = "Launch Space Impact 1108 after installing",
                Checked = true,
                Location = new Point(26, 226),
                AutoSize = true,
                ForeColor = Color.FromArgb(60, 255, 158)
            };

            progress = new ProgressBar
            {
                Location = new Point(24, 266),
                Size = new Size(472, 16),
                Style = ProgressBarStyle.Continuous
            };
            lblStatus = new Label
            {
                Text = "Ready to install. Everything is bundled inside this single file.",
                Location = new Point(24, 290),
                Size = new Size(472, 20),
                ForeColor = Color.FromArgb(165, 186, 218),
                Font = new Font("Segoe UI", 8.5f)
            };

            btnInstall = new Button
            {
                Text = "INSTALL",
                Location = new Point(368, 322),
                Size = new Size(128, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(18, 96, 128),
                ForeColor = Color.White,
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnInstall.FlatAppearance.BorderColor = Color.FromArgb(56, 246, 255);
            btnInstall.Click += OnInstallClick;

            var btnCancel = new Button
            {
                Text = "Close",
                Location = new Point(268, 322),
                Size = new Size(90, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(20, 26, 46),
                ForeColor = Color.FromArgb(200, 212, 232)
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(70, 86, 118);
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lblDir, txtPath, btnBrowse, chkDesktop, chkStartMenu, chkLaunch, progress, lblStatus, btnInstall, btnCancel });
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            if (finished)
            {
                Close();
                return;
            }

            string target = txtPath.Text.Trim();
            if (string.IsNullOrEmpty(target))
            {
                MessageBox.Show(this, "Please select a valid install folder.", Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnInstall.Enabled = false;
            btnBrowse.Enabled = false;
            txtPath.Enabled = false;
            chkDesktop.Enabled = false;
            chkStartMenu.Enabled = false;

            try
            {
                InstallEngine.Install(target, chkDesktop.Checked, chkStartMenu.Checked, (pct, msg) =>
                {
                    progress.Value = Math.Max(0, Math.Min(100, pct));
                    lblStatus.Text = msg;
                    Application.DoEvents();
                });

                finished = true;
                lblStatus.ForeColor = Color.FromArgb(60, 255, 158);
                btnInstall.Text = "FINISH";
                btnInstall.Enabled = true;

                if (chkLaunch.Checked)
                {
                    string exe = Path.Combine(target, "SpaceImpact1108.exe");
                    if (File.Exists(exe))
                    {
                        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = target, UseShellExecute = true });
                    }
                    Close();
                }
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.FromArgb(255, 92, 110);
                lblStatus.Text = "Install failed: " + ex.Message;
                btnInstall.Enabled = true;
                btnBrowse.Enabled = true;
                txtPath.Enabled = true;
                chkDesktop.Enabled = true;
                chkStartMenu.Enabled = true;
            }
        }
    }
}
