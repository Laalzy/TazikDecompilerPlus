using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Globalization;
using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.Metadata;
using ICSharpCode.Decompiler.TypeSystem;

namespace TazikDecompiler
{
    public class Main : Form
    {
        private TextBox txtDllPath = null!;
        private TextBox txtOutputDir = null!;
        private Button btnBrowseDll = null!;
        private Button btnBrowseOutput = null!;
        private Button btnReverse = null!;
        private CheckBox chkLogging = null!;
        private ProgressBar progressBar = null!;
        private Label lblStatus = null!;
        private TextBox txtLog = null!;
        private bool loggingEnabled;

        private string? currentLogFile;
        private readonly object logLock = new object();

        private static readonly HashSet<char> InvalidFileChars = new HashSet<char>(Path.GetInvalidFileNameChars())
        {
            '\\', '/', ':', '*', '?', '"', '<', '>', '|'
        };

        private static readonly HashSet<string> ReservedWindowsNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public Main()
        {
            InitializeComponent();
            ApplyDarkTheme();
        }

        private void InitializeComponent()
        {
            Text = "TazikDecompiler+";
            Size = new Size(720, 600);
            MinimumSize = new Size(620, 500);
            Font = new Font("Segoe UI", 9F);

            Label lblDll = new Label { Text = "DLL file:", AutoSize = true, Location = new Point(12, 15) };
            txtDllPath = new TextBox { Location = new Point(110, 12), Width = 440, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            btnBrowseDll = new Button { Text = "Browse", Location = new Point(560, 10), Width = 90, Anchor = AnchorStyles.Top | AnchorStyles.Right };

            Label lblOut = new Label { Text = "Output folder:", AutoSize = true, Location = new Point(12, 55) };
            txtOutputDir = new TextBox { Location = new Point(110, 52), Width = 440, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            btnBrowseOutput = new Button { Text = "Browse", Location = new Point(560, 50), Width = 90, Anchor = AnchorStyles.Top | AnchorStyles.Right };

            chkLogging = new CheckBox { Text = "Enable logging", AutoSize = true, Location = new Point(12, 90) };
            chkLogging.CheckedChanged += (s, e) => loggingEnabled = chkLogging.Checked;

            btnReverse = new Button
            {
                Text = "Reverse",
                Location = new Point(12, 120),
                Size = new Size(638, 40),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            progressBar = new ProgressBar
            {
                Location = new Point(12, 170),
                Size = new Size(638, 20),
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Visible = false
            };

            lblStatus = new Label
            {
                Text = "Ready",
                Location = new Point(12, 195),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            Label lblLog = new Label { Text = "Output:", AutoSize = true, Location = new Point(12, 225) };
            txtLog = new TextBox
            {
                Location = new Point(12, 245),
                Size = new Size(638, 300),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            Controls.AddRange(new Control[] {
                lblDll, txtDllPath, btnBrowseDll,
                lblOut, txtOutputDir, btnBrowseOutput,
                chkLogging,
                btnReverse,
                progressBar, lblStatus,
                lblLog, txtLog
            });

            btnBrowseDll.Click += BtnBrowseDll_Click;
            btnBrowseOutput.Click += BtnBrowseOutput_Click;
            btnReverse.Click += BtnReverse_Click;
        }

        private void ApplyDarkTheme()
        {
            Color back = Color.FromArgb(30, 30, 30);
            Color fore = Color.FromArgb(220, 220, 220);
            Color controlBack = Color.FromArgb(45, 45, 48);
            Color buttonBack = Color.FromArgb(63, 63, 70);
            Color accent = Color.FromArgb(0, 122, 204);

            BackColor = back;
            ForeColor = fore;

            foreach (Control c in Controls)
            {
                if (c is TextBox tb)
                {
                    tb.BackColor = controlBack;
                    tb.ForeColor = fore;
                    tb.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (c is Button btn)
                {
                    btn.BackColor = buttonBack;
                    btn.ForeColor = fore;
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
                }
                else if (c is Label || c is CheckBox)
                {
                    c.ForeColor = fore;
                }
            }

            btnReverse.BackColor = accent;
            btnReverse.ForeColor = Color.White;
            progressBar.BackColor = controlBack;
            progressBar.ForeColor = accent;
        }

        private void BtnBrowseDll_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "DLL files (*.dll)|*.dll|All files (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtDllPath.Text = ofd.FileName;
                    if (string.IsNullOrWhiteSpace(txtOutputDir.Text))
                    {
                        string dir = Path.GetDirectoryName(ofd.FileName) ?? string.Empty;
                        txtOutputDir.Text = Path.Combine(dir, "decompiled");
                    }
                }
            }
        }

        private void BtnBrowseOutput_Click(object? sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtOutputDir.Text = fbd.SelectedPath;
                }
            }
        }

        private async void BtnReverse_Click(object? sender, EventArgs e)
        {
            string dll = txtDllPath.Text.Trim();
            if (string.IsNullOrEmpty(dll))
            {
                MessageBox.Show("Select a DLL file", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (!File.Exists(dll))
            {
                MessageBox.Show("DLL file not found", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string dllDir = Path.GetDirectoryName(dll) ?? string.Empty;
            string output = txtOutputDir.Text.Trim();
            if (string.IsNullOrEmpty(output))
            {
                output = Path.Combine(dllDir, "decompiled");
                txtOutputDir.Text = output;
            }
            Directory.CreateDirectory(output);

            currentLogFile = loggingEnabled
                ? Path.Combine(dllDir, "tazik_decompiler_log.txt")
                : null;

            btnReverse.Enabled = false;
            progressBar.Visible = true;
            lblStatus.Text = "Running...";
            txtLog.Clear();
            LogMessage($"Starting: {dll} -> {output}");

            try
            {
                await Task.Run(() => Decompile(dll, output));
                progressBar.Visible = false;
                btnReverse.Enabled = true;
                lblStatus.Text = "Completed";
                LogMessage("Process completed.");
            }
            catch (Exception ex)
            {
                progressBar.Visible = false;
                btnReverse.Enabled = true;
                lblStatus.Text = $"Error: {ex.Message}";
                LogMessage($"Error: {ex.Message}");
            }
        }

        private void Decompile(string inputDll, string outputDir)
        {
            var resolver = new UniversalAssemblyResolver(inputDll, false, null);
            string? dllDir = Path.GetDirectoryName(inputDll);
            if (!string.IsNullOrEmpty(dllDir))
                resolver.AddSearchDirectory(dllDir);
            resolver.AddSearchDirectory(RuntimeEnvironment.GetRuntimeDirectory());

          // gemini helped here
            var settings = new DecompilerSettings(LanguageVersion.Latest)
            {
                LoadInMemory = true,
                ThrowOnAssemblyResolveErrors = false
            };

            var decompiler = new CSharpDecompiler(inputDll, resolver, settings);
            var usedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            int successCount = 0;
            int failCount = 0;

            foreach (var type in decompiler.TypeSystem.MainModule.TopLevelTypeDefinitions)
            {
                if (type.Name == "<Module>" ||
                    type.Name.StartsWith("<>") ||
                    type.Name.StartsWith("<PrivateImplementationDetails>"))
                {
                    continue;
                }

                try
                {
                    string code = !type.MetadataToken.IsNil
                   ? decompiler.DecompileAsString(type.MetadataToken)
                   : decompiler.DecompileTypeAsString(new FullTypeName(type.ReflectionName));
                    code = RemoveIlComments(code);

                    string typeFolder = BuildSafeNamespacePath(outputDir, type.Namespace);
                    Directory.CreateDirectory(typeFolder);

                    string shortName = GetShortReflectionName(type);
                    string safeBaseName = SanitizeFileName(shortName, maxLength: 100);
                    string filePath = GetUniqueFilePath(typeFolder, safeBaseName, ".cs", usedPaths);

                    File.WriteAllText(filePath, code, Encoding.UTF8);
                    successCount++;
                    LogMessage($"Decompiled {type.FullName} -> {filePath}");
                }
                catch (Exception ex)
                {
                    failCount++;
                    LogMessage($"Failed to decompile {type.FullName}: {ex.Message}");
                }
            }

            LogMessage($"Finished. Types: {successCount} success, {failCount} failed.");
        }

        private static string GetShortReflectionName(ITypeDefinition type)
        {
            string name = type.ReflectionName;
            if (!string.IsNullOrEmpty(type.Namespace) && name.StartsWith(type.Namespace + "."))
            {
                return name.Substring(type.Namespace.Length + 1);
            }
            return name;
        }

        private static string BuildSafeNamespacePath(string baseDir, string? ns)
        {
            if (string.IsNullOrWhiteSpace(ns))
                return baseDir;

            string current = baseDir;
            foreach (string part in ns.Split('.'))
            {
                if (string.IsNullOrWhiteSpace(part))
                    continue;
                current = Path.Combine(current, SanitizeFileName(part, maxLength: 60));
            }
            return current;
        }

private static bool IsBadFileChar(char c)
        {
            if (c == '+' || InvalidFileChars.Contains(c) || char.IsControl(c) || char.IsWhiteSpace(c))
                return true;

            UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(c);
            return cat == UnicodeCategory.Format
                || cat == UnicodeCategory.PrivateUse
                || cat == UnicodeCategory.OtherNotAssigned
                || cat == UnicodeCategory.Surrogate;
        }

        private static string SanitizeFileName(string rawName, int maxLength = 100)
        {
            var sb = new StringBuilder(rawName.Length);
            bool modified = false;
            bool hasReadableChar = false;

            foreach (char c in rawName)
            {
                if (IsBadFileChar(c))
                {
                    sb.Append('_');
                    if (c != '+')
                        modified = true;
                }
                else
                {
                    sb.Append(c);
                    if (char.IsLetterOrDigit(c))
                        hasReadableChar = true;
                }
            }

            string safe = sb.ToString().Trim(' ', '.', '_');
            if (string.IsNullOrEmpty(safe) || !hasReadableChar)
            {
                safe = "Obfuscated";
                modified = true;
            }

            if (ReservedWindowsNames.Contains(safe))
                safe = "_" + safe;

            if (safe.Length > maxLength)
            {
                safe = safe.Substring(0, maxLength).TrimEnd(' ', '.', '_');
                modified = true;
            }

            if (modified)
            {
                safe = $"{safe}_{ShortHash(rawName)}";
            }

            return safe;
        }

        private static string GetUniqueFilePath(string dir, string baseName, string ext, HashSet<string> usedPaths)
        {
            string candidate = Path.Combine(dir, baseName + ext);
            int i = 1;
            while (!usedPaths.Add(candidate))
            {
                candidate = Path.Combine(dir, $"{baseName}_{i}{ext}");
                i++;
            }
            return candidate;
        }

        private static string ShortHash(string input)
        {
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(hash, 0, 4).Replace("-", "");
        }

        private static string RemoveIlComments(string code)
        {
            var lines = code.Split(new[] { '\n' }, StringSplitOptions.None);
            var result = new List<string>(lines.Length);
            foreach (var line in lines)
            {
                if (!line.TrimStart().StartsWith("//IL_"))
                {
                    result.Add(line);
                }
            }
            return string.Join("\n", result);
        }

        private void LogMessage(string message)
        {
            string line = $"[{DateTime.Now:HH:mm:ss}] {message}";

            if (!IsDisposed)
            {
                if (txtLog.InvokeRequired)
                    txtLog.BeginInvoke(new Action(() => AppendLog(line)));
                else
                    AppendLog(line);
            }

            if (currentLogFile != null)
            {
                lock (logLock)
                {
                    File.AppendAllText(currentLogFile, line + Environment.NewLine);
                }
            }
        }

        private void AppendLog(string line)
        {
            txtLog.AppendText(line + Environment.NewLine);
        }
    }
}
