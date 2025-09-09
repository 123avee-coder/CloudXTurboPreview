using MFORMATSLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CloudXTurboPreview
{
    public partial class Config : Form
    {
        public Config()
        {
            InitializeComponent();
        }

        private void Config_Load(object sender, EventArgs e)
        {
            try
            {
                this.FormBorderStyle = FormBorderStyle.None;
                CheckForIllegalCrossThreadCalls = false;

                serveripcombobox.Items.Add(General.ChannelIP.ToString());

                GetLocalIPAddress();//adds all local ipadresses (ipv4) to combobox replaces (serveripcombobox.Items.Add(Dns.GetHostByName(Dns.GetHostName()).AddressList[0].ToString()));
                serveripcombobox.SelectedIndex = 0;
                ServerPorttxtbox.Text = General.ServerPort.ToString();
                MainContentLocationtxtbox.Text = General.ClipPath;
                BackupContentLocationtxtbox.Text = General.BackupClipPath;
                FillVideoFormats(General.PreviewDefaultOutputFormat);


                if (Convert.ToBoolean(General.BackUpFlag) == true)
                {
                    SwitchToBackUpTrueradioButton.Checked = true;
                }
                else
                {
                    SwitchToBackUpFalseradioButton.Checked = true;
                    BackupContentLocationtxtbox.Enabled = false;
                }
                if (Convert.ToBoolean(General.PlaywithSOM) == true)
                {
                    CheckWithSOMTrueradioButton.Checked = true;
                }
                else
                {
                    CheckWithSOMFalseradioButton.Checked = true;
                }

                
                if (Convert.ToBoolean(General.IsPreviewNDIOut) == true)
                {
                    NDIOutTrueradioButton.Checked = true;
                }
                else
                {
                    NDIOutFalseradioButton.Checked = true;
                    NDIOuttxtbox.Enabled = false;
                }
                NDIOuttxtbox.Text = General.NDIPreviewOutName + "";
                if (Convert.ToBoolean(General.IsPreviewSDIOut) == true)
                {
                    SDIOutTrueradioButton.Checked = true;
                }
                else
                {
                    SDIOutFalseradioButton.Checked = true;
                }

               

                    //Render List
                    List<string> ListViewRenderers = new List<string>();
                    ListViewRenderers.Clear();
                    try
                    {
                        //Create new MRenderer instance to enumerate available renderers
                        MFRendererClass pRender = new MFRendererClass();
                        int nDevices = 0;
                        //Get renderers count
                        pRender.DeviceGetCount(eMFDeviceType.eMFDT_Video, out nDevices);
                        for (int i = 0; i < nDevices; i++)
                        {
                            string strName;
                            int nBusy;
                            pRender.DeviceGetByIndex(eMFDeviceType.eMFDT_Video, i, out strName, out nBusy);
                            ListViewRenderers.Add(strName);
                        }
                        if (pRender != null)
                        {
                            pRender.DeviceClose();
                            if (Marshal.IsComObject(pRender))
                            {
                                Marshal.ReleaseComObject(pRender);
                            }
                        }
                    }
                    catch { }

                    try
                    {
                        SDIPortComboBox.DataSource = ListViewRenderers;
                        if (string.IsNullOrEmpty(General.SDIPreviewOutPort + ""))
                        {
                            SDIPortComboBox.SelectedIndex = 0;
                            return;
                        }
                        SDIPortComboBox.SelectedItem = General.SDIPreviewOutPort + "";
                    }
                    catch (Exception ex)
                    { }
                


                //Validator
                if (Convert.ToBoolean(General.FileValidationCheckPerFrame) == true)
                {
                    rbFileValidationCheckPerFrameTrue.Checked = true;
                }
                else
                {
                    rbFileValidationCheckPerFrameFalse.Checked = true;
                }
                if (General.IsValidateFromMedialooks )
                {
                    rbValidatorApplicationCommunicationModeT.Checked = true;
                }
                else
                {
                    rbValidatorApplicationCommunicationModeF.Checked = true;
                }




                ////RAZ
                txtRedZoneAlertIpAddress.Text = General.RedZoneAlertIpAddress;
                txtRedZoneAlertPort.Text = General.RedZoneAlertPort;
                txtTextFilePath.Text = General.PassFailFilepath;
                txtFileFormats.Text = General.FileFormats;


                //Database
                txtDBName.Text = General.DatabaseName;
                txtTableName.Text = General.DatabaseTableName;
                txtCNF.Text = General.DatabaseCNFKey;
                txtCmdTimeOut.Text = General.DatabaseName;

            }

            catch { }
        }


        private void FillVideoFormats(string PreviewDefaultOutputFormat)
        {
            comboBoxVideoFormat.Items.Clear();
            int SelectedCount = 14;
            foreach (eMVideoFormat videoFormats in Enum.GetValues(typeof(eMVideoFormat)))
                if (!videoFormats.ToString().Contains("3D"))
                {
                    comboBoxVideoFormat.Items.Add(videoFormats);
                    if(videoFormats.ToString() == PreviewDefaultOutputFormat)
                    {
                        SelectedCount = ((int)videoFormats);
                    }
                }


            comboBoxVideoFormat.SelectedIndex = SelectedCount;

            General.RenderObj.InitVideoScaleFormats();
           
        }
        public void GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    serveripcombobox.Items.Add(ip.ToString());
                }
            }

        }

       

        private void Savebutton_Click(object sender, EventArgs e)
        {
            try
            {
                string path = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) + "\\Config.xml";
                if (File.Exists(path))
                {
                    DataSet dtset = new DataSet();
                    dtset.ReadXml(path);
                    if (dtset != null)
                    {
                        //General
                        dtset.Tables["SERVER"].Rows[0]["ServerIP"] = serveripcombobox.Text;
                        dtset.Tables["SERVER"].Rows[0]["ServerPort"] = ServerPorttxtbox.Text;
                        dtset.Tables["SERVER"].Rows[0]["PrimaryContentLocation"] = MainContentLocationtxtbox.Text;
                        dtset.Tables["SERVER"].Rows[0]["SecondaryContentLocation"] = BackupContentLocationtxtbox.Text;
                        dtset.Tables["SERVER"].Rows[0]["SwitchToBackUp"] = SwitchToBackUpTrueradioButton.Checked ? "True" : "False";
                        dtset.Tables["SERVER"].Rows[0]["CheckWithSOM"] = CheckWithSOMTrueradioButton.Checked ? "True" : "False";
                       
                       //File Output
                        dtset.Tables["PREVIEW"].Rows[0]["PreviewDefaultOutputFormat"] = comboBoxVideoFormat.Text;
                        dtset.Tables["PREVIEW"].Rows[0]["PreviewNDIOut"] = NDIOutTrueradioButton.Checked ? "True" : "False";
                        dtset.Tables["PREVIEW"].Rows[0]["PreviewNDIOutName"] = NDIOuttxtbox.Text;
                        dtset.Tables["PREVIEW"].Rows[0]["PreviewSDIOut"] = SDIOutTrueradioButton.Checked ? "True" : "False";
                        dtset.Tables["PREVIEW"].Rows[0]["PreviewSDIOutPort"] = SDIPortComboBox.Text;


                        //File Validation
                        dtset.Tables["VALIDATION"].Rows[0]["FileValidationCheckMode"] = rbValidatorApplicationCommunicationModeT.Checked ? "True" : "False";
                        dtset.Tables["VALIDATION"].Rows[0]["FileValidationCheckPerFrame"] = rbFileValidationCheckPerFrameTrue.Checked ? "True" : "False";
                        
                        dtset.Tables["VALIDATION"].Rows[0]["TextFilePath"] = txtTextFilePath.Text;
                        dtset.Tables["VALIDATION"].Rows[0]["FileFormats"] = txtFileFormats.Text;
                        dtset.Tables["VALIDATION"].Rows[0]["RedZoneAlertIpAddress"] = txtRedZoneAlertIpAddress.Text;
                        dtset.Tables["VALIDATION"].Rows[0]["RedZoneAlertPort"] = txtRedZoneAlertPort.Text;


                        dtset.Tables["DATABASE"].Rows[0]["DatabaseName"]= General.DatabaseName;
                        dtset.Tables["DATABASE"].Rows[0]["DatabaseTableName"]= General.DatabaseTableName;
                        dtset.Tables["DATABASE"].Rows[0]["DatabaseCommandTimeout"] = General.DatabaseCommandTimeout;
                        dtset.Tables["DATABASE"].Rows[0]["DatabaseCNFKey"]= General.DatabaseCNFKey;

                        dtset.WriteXml(path);

                        //CreateConnectionForGeneralProcess(Connectionstring);
                    }
                }
            }
            catch (Exception ex)
            {
                //Log(" [ClassProgram](ReadConfig) , Error is: " + ex.ToString());
            }
           
              
                this.Close();
           
        }

        private void button3_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void NDIOutTrueradioButton_CheckedChanged(object sender, EventArgs e)
        {
            if (!NDIOutTrueradioButton.Checked)
            {
                NDIOuttxtbox.Enabled = false;
                return;
            }
            NDIOuttxtbox.Enabled = true;
        }

        // Enable form move from header
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;

        private void panel8_MouseDown(object sender, MouseEventArgs e)
        {
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }

        private void SDIOutTrueradioButton_CheckedChanged(object sender, EventArgs e)
        {
            if (!SDIOutTrueradioButton.Checked)
            {
                SDIPortComboBox.Enabled = false;
                return;
            }
            SDIPortComboBox.Enabled = true;
        }
    }
}
