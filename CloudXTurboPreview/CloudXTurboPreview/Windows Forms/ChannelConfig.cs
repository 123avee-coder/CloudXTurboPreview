using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace CloudXTurboPreview.Windows_Forms
{
    public partial class ChannelConfig : Form
    {
        private List<Channels> ChannelsList = new List<Channels>();
        public ChannelConfig()
        {
            InitializeComponent();
        }
        private void BindChannelsToListView()
        {
            // Clear old data
            listViewChannelList.Items.Clear();
            listViewChannelList.Columns.Clear();

            // Add only one column for Abbreviation
            listViewChannelList.Columns.Add("Channel List", 275, HorizontalAlignment.Left);

            listViewChannelList.OwnerDraw = true;

            // Handle drawing column headers listViewChannelList
            listViewChannelList.DrawColumnHeader += (s, e) =>
            {
                using (SolidBrush backBrush = new SolidBrush(Color.FromArgb(64,64,64)))
                using (SolidBrush textBrush = new SolidBrush(Color.White))
                using (Font headerFont = new Font("Segoe UI", 13, FontStyle.Regular)) // 👈 custom font size + style
                {
                    e.Graphics.FillRectangle(backBrush, e.Bounds);
                    e.Graphics.DrawRectangle(Pens.Black, e.Bounds); // optional border

                    TextRenderer.DrawText(
                        e.Graphics,
                        e.Header.Text,
                        headerFont,            // 👈 apply here
                        e.Bounds,
                        textBrush.Color,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left
                    );
                }
            };
           

            // Handle drawing items normally
            listViewChannelList.DrawItem += (s, e) =>
            {
                e.DrawDefault = true;  
            };
            

            listViewMapChannelList.OwnerDraw = true;

            // Handle drawing column headers listViewMapChannelList
            listViewMapChannelList.DrawColumnHeader += (s, e) =>
            {
                using (SolidBrush backBrush = new SolidBrush(Color.FromArgb(64, 64, 64)))
                using (SolidBrush textBrush = new SolidBrush(Color.White))
                using (Font headerFont = new Font("Segoe UI", 13, FontStyle.Regular)) // 👈 custom font size + style
                {
                    e.Graphics.FillRectangle(backBrush, e.Bounds);
                    e.Graphics.DrawRectangle(Pens.Black, e.Bounds); // optional border

                    TextRenderer.DrawText(
                        e.Graphics,
                        e.Header.Text,
                        headerFont,            // 👈 apply here
                        e.Bounds,
                        textBrush.Color,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left
                    );
                }
            };

            // Handle drawing items normally
            listViewMapChannelList.DrawItem += (s, e) =>
            {
                e.DrawBackground();
                e.DrawText();
                e.DrawDefault = true;  // let Windows draw the rows
            };


            // Add only one column for Abbreviation
            listViewMapChannelList.Columns.Add("Map Channel List", 293, HorizontalAlignment.Left);
            // Add rows (only abbreviation will show)
            foreach (var channel in ChannelsList)
            {
                var item = new ListViewItem(channel.Abbreviation);
                item.Tag = channel.UID; // <-- Keep UID hidden
                listViewChannelList.Items.Add(item);
            }

            // Resize column
            listViewChannelList.AutoResizeColumns(ColumnHeaderAutoResizeStyle.HeaderSize);
            listViewChannelList.View = View.Details;
            listViewChannelList.FullRowSelect = true;
            listViewMapChannelList.HideSelection = false;
            listViewChannelList.BackColor = Color.Black;
            listViewChannelList.ForeColor = Color.White;
            
            listViewMapChannelList.AutoResizeColumns(ColumnHeaderAutoResizeStyle.HeaderSize);
            listViewMapChannelList.View = View.Details;
            listViewMapChannelList.FullRowSelect = true;
            listViewMapChannelList.HideSelection = false;
            listViewMapChannelList.BackColor = Color.Black;
            listViewMapChannelList.ForeColor = Color.White;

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
      
        private void LoadChannelsFromDatabase()
        {
            ChannelsList.Clear();

            // If you're using actual database query
            string Query = "SELECT UID, Name, Abbreviation FROM channels";
            DataTable dt = General.GEtDbData(Query);

            if (dt != null && dt.Rows.Count > 0)
            {
                foreach (DataRow row in dt.Rows)
                {
                    string uid = row["UID"].ToString();
                    string name = row["Name"].ToString();
                    string abbreviation = row["Abbreviation"].ToString();

                    ChannelsList.Add(new Channels
                    {
                        UID = uid,
                        Name = name,
                        Abbreviation = abbreviation,
                        Status = "False"
                    });
                }
            }
            BindChannelsToListView();

        }


        private void LoadMapChannel()
        {
            try
            {
                string fileName = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "ChannelConfig.xml");

                if (!File.Exists(fileName))
                    return;

                //  Read XML first
                DataSet objDs = new DataSet();
                objDs.ReadXml(fileName);

                DataTable xmlTable = objDs.Tables["DataConfig"];
                if (xmlTable == null || xmlTable.Rows.Count == 0)
                    return;

                // Build list of ChannelIds from XML
                List<string> channelIds = xmlTable.AsEnumerable()
                                                  .Select(r => $"'{r["ChannelId"].ToString()}'")
                                                  .ToList();

                if (channelIds.Count == 0)
                    return;

                string idList = string.Join(",", channelIds);

                // Fetch channels from DB only for XML IDs
                string query = $"SELECT uid AS ChannelId, abbreviation AS ChannelName, 'MAIN' AS Server " +
                               $"FROM channels WHERE uid IN ({idList}) ORDER BY ChannelName";

                DataTable dbTable = General.GEtDbData(query);
                if (dbTable == null || dbTable.Rows.Count == 0)
                    return;

                dbTable.TableName = "DataConfig";


                //  Bind to materialListView2
                listViewMapChannelList.Items.Clear();
                foreach (DataRow row in dbTable.Rows)
                {
                    ListViewItem item = new ListViewItem(row["ChannelName"].ToString());
                    item.SubItems.Add(row["Server"].ToString());
                    item.Tag = row["ChannelId"].ToString();
                    listViewMapChannelList.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading channel config: " + ex.Message);
            }
        }

        private void ChannelConfig_Load(object sender, EventArgs e)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            CheckForIllegalCrossThreadCalls = false;
            EnableDarkScrollBars(listViewChannelList);
            EnableDarkScrollBars(listViewMapChannelList);
            LoadChannelsFromDatabase();
            LoadMapChannel();
        }

        private void materialButton1_Click(object sender, EventArgs e)
        {
            CopyItemsWithCheck(listViewChannelList, listViewMapChannelList);
        }

        private void materialButton2_Click(object sender, EventArgs e)
        {
            RemoveSelectedItems(listViewMapChannelList);
        }
        /// <summary>
        /// Copies selected items from source to target list, prevents duplicates
        /// </summary>
        private void CopyItemsWithCheck(ListView from, ListView to)
        {
            if (from.SelectedItems.Count > 0)
            {
                to.BeginUpdate();

                foreach (ListViewItem selectedItem in from.SelectedItems)
                {
                    // Check if the item already exists in the target list
                    bool exists = to.Items.Cast<ListViewItem>()
                                          .Any(i => i.Text == selectedItem.Text);

                    if (!exists)
                    {
                        // Clone and add if it doesn’t exist
                        ListViewItem cloned = (ListViewItem)selectedItem.Clone();
                        to.Items.Add(cloned);
                    }
                    else
                    {
                        MessageBox.Show(selectedItem.Text + " already exists");
                    }
                }

                to.EndUpdate();
                to.Refresh();
                to.Invalidate();
            }
        }
        /// <summary>
        /// Removes selected items from a list
        /// </summary>
        private void RemoveSelectedItems(ListView list)
        {
            if (list.SelectedItems.Count == 0) return;

            list.BeginUpdate();

            for (int i = list.SelectedItems.Count - 1; i >= 0; i--)
            {
                list.Items.Remove(list.SelectedItems[i]);
            }

            list.EndUpdate();
            list.Refresh();
            list.Invalidate();
        }

        private void materialButton3_Click(object sender, EventArgs e)
        {
            try
            {
                string path = Path.Combine(
                    Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "ChannelConfig.xml");

                // Create root element
                XmlDocument doc = new XmlDocument();

                XmlElement root;
                if (File.Exists(path))
                {
                    doc.Load(path);
                    root = doc.DocumentElement;
                }
                else
                {
                    root = doc.CreateElement("DocumentElement");
                    doc.AppendChild(root);
                }

                // Remove old DataConfig nodes
                root.RemoveAll();

                // Save each item from materialListView2
                foreach (ListViewItem item in listViewMapChannelList.Items)
                {
                    XmlElement dataConfig = doc.CreateElement("DataConfig");

                    XmlElement channelId = doc.CreateElement("ChannelId");
                    channelId.InnerText = item.Tag?.ToString();
                    dataConfig.AppendChild(channelId);

                    XmlElement channelName = doc.CreateElement("ChannelName");
                    channelName.InnerText = item.Text; // ListView item text as ChannelName
                    dataConfig.AppendChild(channelName);

                    root.AppendChild(dataConfig);
                }

                // Save XML
                doc.Save(path);

                MessageBox.Show("Config saved.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error while saving: " + ex.Message);
            }
            finally
            {
                LoadMapChannel();
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            // draw custom border
            using (Pen p = new Pen(Color.DimGray, 2))   // 👈 set your border color here
            {
                Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
                e.Graphics.DrawRectangle(p, rect);
            }
        }
        #region Custom Scroll bar for listview
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        private void EnableDarkScrollBars(Control ctrl)
        {
            // SetWindowTheme(ctrl.Handle, "Explorer", "List;ListItems");
            //SetWindowTheme(ctrl.Handle, "DarkMode_Explorer", "ScrollBar;Header");
            SetWindowTheme(ctrl.Handle, "DarkMode_Explorer", "List;ListItems");
        }
        #endregion

        
    }
}
