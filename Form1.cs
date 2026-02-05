using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HDiffTools
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct PkgHeaderInfo
    {
        public uint magicNum;
        public uint pkgHeaderVersion;
        public uint pkgType;
        public uint pkgEncType;
        public uint pkgDataSize;
        public uint pkgDataCRC32;
        public uint patchFileSize;
        public uint oldFileSize;
        public uint oldFileCRC32;
        public uint newFileSize;
        public uint newFileCRC32;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] newFileInfo;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
        public byte[] userDefine;
        public uint pkgHeaderCRC32;

        public static PkgHeaderInfo Create()
        {
            PkgHeaderInfo h = new PkgHeaderInfo();
            h.magicNum = 0x6b636553;
            h.newFileInfo = new byte[32];
            h.userDefine = new byte[48];
            return h;
        }
    }

    public partial class Form1 : Form
    {
        private TextBox txtOldPath, txtNewPath, txtUserDefine, txtBlankPath, txtLog;
        private CheckBox chkNoEncrypt, chkCompress, chkDiff;
        private Label lblBlank;
        private Button btnBlank;

        public Form1()
        {
            this.Text = "HPatchLite (hdiffi) 固件打包工具 v1.1";
            this.Size = new System.Drawing.Size(620, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            InitializeCustomLayout();
        }

        private void InitializeCustomLayout()
        {
            int top = 20;
            AddLabel("旧固件路径 (*_Release.bin):", top);
            txtOldPath = AddTextBox(top += 20, 450);
            AddBrowseButton(top, (s, e) => SelectFile(txtOldPath));

            AddLabel("新固件路径 (*_Release.bin):", top += 40);
            txtNewPath = AddTextBox(top += 20, 450);
            AddBrowseButton(top, (s, e) => SelectFile(txtNewPath));

            AddLabel("自定义信息 (UserDefine):", top += 40);
            txtUserDefine = AddTextBox(top += 20, 540);

            chkNoEncrypt = new CheckBox { Text = "生成原始包", Left = 20, Top = top += 40, Checked = false, AutoSize = true };
            chkCompress = new CheckBox { Text = "生成压缩包", Left = 120, Top = top, Checked = true, AutoSize = true };
            chkDiff = new CheckBox { Text = "生成双向差分包", Left = 220, Top = top, Checked = true, AutoSize = true };

            chkCompress.CheckedChanged += (s, e) => {
                lblBlank.Visible = btnBlank.Visible = txtBlankPath.Visible = chkCompress.Checked;
            };

            this.Controls.Add(chkNoEncrypt);
            this.Controls.Add(chkCompress);
            this.Controls.Add(chkDiff);

            lblBlank = AddLabel("BLANK.bin 路径 (默认为exe所在目录):", top += 30);
            txtBlankPath = AddTextBox(top += 20, 450);
            btnBlank = AddBrowseButton(top, (s, e) => SelectFile(txtBlankPath));
            lblBlank.Visible = btnBlank.Visible = txtBlankPath.Visible = chkCompress.Checked;

            Button btnGo = new Button { Text = "开始任务", Top = top += 50, Left = 20, Width = 540, Height = 45, BackColor = System.Drawing.Color.LightGreen };
            btnGo.Click += OnStart;
            this.Controls.Add(btnGo);

            txtLog = new TextBox { Multiline = true, Top = top += 60, Left = 20, Width = 540, Height = 140, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new System.Drawing.Font("Consolas", 9) };
            this.Controls.Add(txtLog);
        }

        private void OnStart(object sender, EventArgs e)
        {
            if (!File.Exists(txtNewPath.Text)) { MessageBox.Show("请选择新固件！"); return; }

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string hdiffi = Path.Combine(baseDir, "hdiffi.exe");
                string workDir = Path.GetDirectoryName(txtNewPath.Text);

                // --- 1. 解析新固件命名 (处理时间戳) ---
                string newFull = Path.GetFileNameWithoutExtension(txtNewPath.Text);
                string[] newParts = newFull.Split('_');
                string ver = newParts.Length > 0 ? newParts[0] : "Ver";
                string ts = newParts.Length > 1 ? newParts[1] : "0";

                // --- 2. 解析旧固件命名 (处理时间戳) ---
                string oldVer = "Old", oldTs = "0";
                if (File.Exists(txtOldPath.Text))
                {
                    string oldFull = Path.GetFileNameWithoutExtension(txtOldPath.Text);
                    string[] oldParts = oldFull.Split('_');
                    oldVer = oldParts.Length > 0 ? oldParts[0] : "OldVer";
                    oldTs = oldParts.Length > 1 ? oldParts[1] : "0";
                }

                // 原始固件打包
                if (chkNoEncrypt.Checked)
                {
                    string originOut = Path.Combine(workDir, string.Format("{0}_{1}_Origin.bin", ver, ts));
                    PackFile(txtNewPath.Text, originOut, 1);
                    Log("成功: 原始固件 -> " + Path.GetFileName(originOut));
                }

                // 压缩固件打包
                if (chkCompress.Checked)
                {
                    string blankFile = string.IsNullOrEmpty(txtBlankPath.Text) ? Path.Combine(baseDir, "BLANK.bin") : txtBlankPath.Text;
                    if (File.Exists(blankFile))
                    {
                        string compOut = Path.Combine(workDir, string.Format("{0}_{1}_comp.bin", ver, ts));
                        InvokeLite(hdiffi, string.Format("-c-tuz-1024 -f \"{0}\" \"{1}\" \"{2}.tmp\"", blankFile, txtNewPath.Text, compOut));
                        PackFile(compOut + ".tmp", compOut, 2, blankFile, txtNewPath.Text);
                        Log("成功: 压缩固件 -> " + Path.GetFileName(compOut));
                    }
                    else
                    {
                        Log("跳过压缩: 未找到 " + blankFile);
                    }
                }

                // 差分固件生成 (双向)
                if (chkDiff.Checked && File.Exists(txtOldPath.Text))
                {
                    // 方向 A: 旧 -> 新 (常规升级)
                    string diffOutA = Path.Combine(workDir, string.Format("{0}_{1}_to_{2}_{3}.bin", oldVer, oldTs, ver, ts));
                    Log(string.Format("正在生成差分 [旧->新]: {0} -> {1}", oldVer, ver));
                    InvokeLite(hdiffi, string.Format("-c-tuz-1024 -f \"{0}\" \"{1}\" \"{2}.tmp\"", txtOldPath.Text, txtNewPath.Text, diffOutA));
                    PackFile(diffOutA + ".tmp", diffOutA, 3, txtOldPath.Text, txtNewPath.Text);
                    Log("成功: " + Path.GetFileName(diffOutA));

                    // 方向 B: 新 -> 旧 (回滚差分)
                    string diffOutB = Path.Combine(workDir, string.Format("{0}_{1}_to_{2}_{3}.bin", ver, ts, oldVer, oldTs));
                    Log(string.Format("正在生成差分 [新->旧]: {0} -> {1}", ver, oldVer));
                    InvokeLite(hdiffi, string.Format("-c-tuz-1024 -f \"{0}\" \"{1}\" \"{2}.tmp\"", txtNewPath.Text, txtOldPath.Text, diffOutB));
                    PackFile(diffOutB + ".tmp", diffOutB, 3, txtNewPath.Text, txtOldPath.Text);
                    Log("成功: " + Path.GetFileName(diffOutB));
                }
            }
            catch (Exception ex) { Log("异常: " + ex.Message); }
        }

        // --- 核心工具方法保持不变 ---
        private void InvokeLite(string exe, string args)
        {
            if (!File.Exists(exe)) throw new Exception("缺失工具: " + exe);
            ProcessStartInfo psi = new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false };
            using (Process p = Process.Start(psi)) { if (p != null) p.WaitForExit(); }
        }

        private void PackFile(string src, string dst, uint type, string oldF = null, string newF = null)
        {
            PkgHeaderInfo h = PkgHeaderInfo.Create();
            byte[] data = File.ReadAllBytes(src);
            byte[] infoRef = File.ReadAllBytes(newF ?? src);

            h.pkgType = type;
            h.pkgDataSize = (uint)data.Length;
            h.patchFileSize = h.pkgDataSize;
            h.pkgDataCRC32 = CalculateCRC(data);
            h.newFileSize = (uint)infoRef.Length;
            h.newFileCRC32 = CalculateCRC(infoRef);

            if (infoRef.Length > 0x4020) Array.Copy(infoRef, 0x4000, h.newFileInfo, 0, 32);
            byte[] u = Encoding.UTF8.GetBytes(txtUserDefine.Text ?? "");
            Array.Copy(u, 0, h.userDefine, 0, Math.Min(u.Length, 48));

            if (oldF != null && File.Exists(oldF))
            {
                byte[] oData = File.ReadAllBytes(oldF);
                h.oldFileSize = (uint)oData.Length;
                h.oldFileCRC32 = CalculateCRC(oData);
            }

            byte[] rawH = StructToBytes(h);

            h.pkgHeaderCRC32 = CalculateCRC(rawH.Take(124).ToArray());

            using (FileStream fs = new FileStream(dst, FileMode.Create))
            {
                byte[] head = StructToBytes(h);
                fs.Write(head, 0, head.Length);
                fs.Write(data, 0, data.Length);
            }
            if (src.EndsWith(".tmp")) File.Delete(src);
        }

        private uint CalculateCRC(byte[] data)
        {
            uint c = 0xFFFFFFFF;
            for (int i = 0; i < data.Length; i++)
            {
                c ^= data[i];
                for (int j = 0; j < 8; j++)
                    c = (c >> 1) ^ (0xEDB88320 & (uint)-(c & 1));
            }
            return ~c;
        }

        private byte[] StructToBytes(PkgHeaderInfo h)
        {
            int s = Marshal.SizeOf(h);
            byte[] b = new byte[s];
            IntPtr p = Marshal.AllocHGlobal(s);
            Marshal.StructureToPtr(h, p, true);
            Marshal.Copy(p, b, 0, s);
            Marshal.FreeHGlobal(p);
            return b;
        }

        private Label AddLabel(string text, int top) { Label l = new Label { Text = text, Left = 20, Top = top, AutoSize = true }; this.Controls.Add(l); return l; }
        private TextBox AddTextBox(int top, int width) { TextBox t = new TextBox { Left = 20, Top = top, Width = width }; this.Controls.Add(t); return t; }
        private Button AddBrowseButton(int top, EventHandler click) { Button b = new Button { Text = "...", Left = 480, Top = top - 2, Width = 80 }; b.Click += click; this.Controls.Add(b); return b; }
        private void SelectFile(TextBox target) { using (OpenFileDialog ofd = new OpenFileDialog { Filter = "bin文件|*.bin" }) { if (ofd.ShowDialog() == DialogResult.OK) target.Text = ofd.FileName; } }
        private void Log(string msg) { txtLog.AppendText(string.Format("[{0:HH:mm:ss}] {1}\r\n", DateTime.Now, msg)); }
    }
}