using HDiffTools.Core;
using System;
using System.IO;
using System.Windows.Forms;

namespace HDiffTools
{
    public partial class Form1 : Form
    {
        private TextBox txtOldPath, txtNewPath, txtUserDefine, txtBlankPath, txtLog;
        private CheckBox chkNoEncrypt, chkCompress, chkDiff;
        private Label lblBlank;
        private Button btnBlank;

        public Form1()
        {
            this.Text = "HPatchLite (hdiffi) 固件差分工具 v2.0.3";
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

            chkCompress.CheckedChanged += (s, e) =>
            {
                lblBlank.Visible = btnBlank.Visible = txtBlankPath.Visible = chkCompress.Checked;
            };

            this.Controls.Add(chkNoEncrypt);
            this.Controls.Add(chkCompress);
            this.Controls.Add(chkDiff);

            lblBlank = AddLabel("BLANK.bin 路径 (留空使用内置文件):", top += 30);
            txtBlankPath = AddTextBox(top += 20, 450);
            btnBlank = AddBrowseButton(top, (s, e) => SelectFile(txtBlankPath));
            lblBlank.Visible = btnBlank.Visible = txtBlankPath.Visible = chkCompress.Checked;

            Button btnGo = new Button { Text = "开始生成", Top = top += 50, Left = 20, Width = 540, Height = 45, BackColor = System.Drawing.Color.LightGreen };
            btnGo.Click += OnStart;
            this.Controls.Add(btnGo);

            txtLog = new TextBox { Multiline = true, Top = top += 60, Left = 20, Width = 540, Height = 140, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new System.Drawing.Font("Consolas", 9) };
            this.Controls.Add(txtLog);
        }

        private void OnStart(object sender, EventArgs e)
        {
            if (!File.Exists(txtNewPath.Text))
            {
                MessageBox.Show("请选择新固件！");
                return;
            }

            try
            {
                FirmwarePackageOptions options = new FirmwarePackageOptions
                {
                    NewFirmwarePath = txtNewPath.Text,
                    OldFirmwarePath = txtOldPath.Text,
                    BlankFilePath = txtBlankPath.Text,
                    UserDefine = txtUserDefine.Text,
                    GenerateOrigin = chkNoEncrypt.Checked,
                    GenerateCompressed = chkCompress.Checked,
                    GenerateBidirectionalDiff = chkDiff.Checked,
                    ToolDirectory = AppDomain.CurrentDomain.BaseDirectory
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

        private Label AddLabel(string text, int top)
        {
            Label label = new Label { Text = text, Left = 20, Top = top, AutoSize = true };
            this.Controls.Add(label);
            return label;
        }

        private TextBox AddTextBox(int top, int width)
        {
            TextBox textBox = new TextBox { Left = 20, Top = top, Width = width };
            this.Controls.Add(textBox);
            return textBox;
        }

        private Button AddBrowseButton(int top, EventHandler click)
        {
            Button button = new Button { Text = "...", Left = 480, Top = top - 2, Width = 80 };
            button.Click += click;
            this.Controls.Add(button);
            return button;
        }

        private void SelectFile(TextBox target)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog { Filter = "bin文件|*.bin" })
            {
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    target.Text = openFileDialog.FileName;
                }
            }
        }

        private void Log(string msg)
        {
            txtLog.AppendText(string.Format("[{0:HH:mm:ss}] {1}\r\n", DateTime.Now, msg));
        }
    }
}
