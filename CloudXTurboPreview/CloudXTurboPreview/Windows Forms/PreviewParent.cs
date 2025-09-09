using CloudXTurboPreview.Windows_Forms;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CloudXTurboPreview
{
    public partial class PreviewParent : Form
    {

        #region Parameter
        public ObservableCollection<RowDetailData> ItemDetailList = new ObservableCollection<RowDetailData>();

        private bool IsAllData = true;
        private string _SearchByDate = "Today";

        private bool _isInitializing = true;
        private string _SearchBy = "parentid";
        public string SearchBy
        {
            get
            {
                return _SearchBy;
            }
            set
            {
                _SearchBy = value;
            }
        }
        public string SearchByDate
        {
            get
            {
                return _SearchByDate;
            }
            set
            {
                _SearchByDate = value;
            }
        }
        #endregion
        public PreviewParent()
        {
            InitializeComponent();
        }

        private void PreviewParent_Load(object sender, EventArgs e)
        {
           
            this.FormBorderStyle = FormBorderStyle.None;
            CheckForIllegalCrossThreadCalls = false;
            lbAdmin.Text = "  " + General.PreviewUser.ToUpper();
            lbDate.Text= DateTime.Now.ToLongDateString();
            

            if (General.IsConnected)
            {
                string imagePath = System.IO.Path.Combine(Application.StartupPath, "Images", "Green.gif");
                DBPic.Image = Image.FromFile(imagePath);
            }
            else
            {
                string imagePath = System.IO.Path.Combine(Application.StartupPath, "Images", "Red.gif");
                DBPic.Image = Image.FromFile(imagePath);
            }

            LoadList();
            // GetCurrentData();
            SetPanelTag();
            BindChannelName(General.ChannelId);
            dmbPreviewStatus.SelectedIndex = 1;
            CbSegment.SelectedIndex = 1;
           
            _isInitializing = false;
            LoadData(sender, e);
            this.WindowState = FormWindowState.Minimized;
            btnMax.Text = "2";
            this.WindowState = FormWindowState.Maximized;

        }


        #region Custom Header

        // Enable form move from header
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;


        private void panel8_MouseDown_1(object sender, MouseEventArgs e)
        {
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }

        private void button3_Click(object sender, EventArgs e)
        {

        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnMin_Click(object sender, EventArgs e)
        {
            // Minimize the form
            this.WindowState = FormWindowState.Minimized;
        }

        private void btnMax_Click(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Maximized)
            {
                btnMax.Text = "1";
                this.WindowState = FormWindowState.Normal;
            }
            else
            {
                btnMax.Text = "2";
                this.WindowState = FormWindowState.Maximized;
            }
            
        }
       
        private void panel8_MouseUp(object sender, MouseEventArgs e)
        {
            if (this.WindowState != FormWindowState.Maximized)
            {
                btnMax.Text = "1";
            }
        }

        private void panel8_MouseMove(object sender, MouseEventArgs e)
        {
            if (this.WindowState != FormWindowState.Maximized)
            {
                btnMax.Text = "1";
            }
        }
        #endregion
        private void PreviewList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void panel7_Paint(object sender, PaintEventArgs e)
        {

        }

        private void btnSetting_Click(object sender, EventArgs e)
        {
            //Config ObjConfig = new Config();
            //ObjConfig.ShowDialog();
            ChannelConfig channelConfig = new ChannelConfig();
            channelConfig.StartPosition = FormStartPosition.CenterParent;
            channelConfig.ShowDialog();
            //ChannelMap channelMap = new ChannelMap();
            //channelMap.ShowDialog();

        }
        #region Bind Channel Name
        // Bind All Device Name

      
        private void BindChannelName(string ChannelId)
        {
            try
            {

                string query = $"select Distinct B.Abbreviation as Name ,A.Channelid from webplaylistviewer AS  A inner join channels AS  B on A.channelid =B.UID  where A.channelid in({ChannelId} ) order by channelid";
                DataTable dtlist = General.GEtDbData(query);
                if (dtlist!=null && dtlist.Rows.Count > 0)
                {
                    // Insert "Select Channel" row at top
                    DataRow dr = dtlist.NewRow();
                    dr["Name"] = "Select Channel";
                    dr["Channelid"] = "0"; 
                    dtlist.Rows.InsertAt(dr, 0);

                    CbChannel.DataSource = dtlist;
                    CbChannel.DisplayMember = "Name";
                    CbChannel.ValueMember = "Channelid";
                }
                else
                {
                    // Clear ComboBox if no data
                    CbChannel.DataSource = null;
                    CbChannel.Items.Clear();
                    CbChannel.Text = "No Channel Found";
                }
            }
            catch (Exception)
            {
            }


        }
        #endregion


        #region Bind Playlist Name

        private async Task BindPlaylistName(string channelId, string startDate, string endDate)
        {
            try
            {
                // Build query using string interpolation since GEtDbData doesn't support parameters
                string query = $@"
                                SELECT PlaylistName, DATE_FORMAT(playlistdate, '%d-%m-%Y') AS Date
                                FROM webplaylistviewer
                                WHERE channelid = '{channelId}'
                                  AND playlistdate >= '{startDate}' 
                                  AND playlistdate <= '{endDate}'
                                GROUP BY PlaylistName, playlistdate
                                ORDER BY playlistdate";

                // Execute on background thread to avoid UI freeze
                DataTable dtlist = await Task.Run(() => General.GEtDbData(query));

                // Bind ComboBox or clear if no data
                if (dtlist?.Rows.Count > 0)
                {
                    CbPlaylist.DataSource = dtlist;
                    CbPlaylist.DisplayMember = "PlaylistName";
                    CbPlaylist.ValueMember = "PlaylistName";
                    CbPlaylist.SelectedIndex = 0;
                }
                else
                {
                    CbPlaylist.DataSource = null;
                    CbPlaylist.Items.Clear();
                    CbPlaylist.Text = "No Playlist Found";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                CbPlaylist.DataSource = null;
                CbPlaylist.Items.Clear();
                CbPlaylist.Text = "Error Loading Playlists";
            }
        }
        #endregion

        #region Load Data according to which panel's control triggered the event

        //set Panel Tag 
        private void SetPanelTag()
        {
            //Set panelMainSearch Tag
            panelMainSearch.Tag = "P1";

            //Set panelPlaylistFilter Tag
            panelPlaylistFilter.Tag = "P2";
        }

        /// <summary>
        /// Handles data loading based on which panel's control triggered the event.
        /// Sets the IsAllData flag depending on the source panel and refreshes the data.
        /// </summary>
        /// <param name="sender">The control that triggered the event (expected to be inside either panelMainSearch or panelPlaylistFilter)</param>
        /// <param name="e">Event arguments</param>
        private async void LoadData(object sender, EventArgs e)
        {
            try
            {
                // Cast the sender to a Control to access its properties
                string tag = "P1";

                if (sender is Control control)
                {
                    // Walk up the hierarchy to find the panel with a Tag
                    Control parent = control;
                    while (parent != null && !(parent is Panel && parent.Tag != null))
                    {
                        parent = parent.Parent;
                    }

                    if (parent != null && parent.Tag != null)
                        tag = parent.Tag.ToString();
                }

                if (tag == "P1") // panelMainSearch
                {
                    IsAllData = true;
                }
                else if (tag == "P2") // panelPlaylistFilter
                {
                    IsAllData = false;
                }
              
                // Refresh the data display regardless of which panel was the source
                await  RefreshData();
              
            }
            catch (Exception ex)
            {
                // Log or handle exception properly
                // Example: Logger.Error(ex, "Error in LoadData method");
            }
        }



        /// <summary>
        /// Refreshes the data display by gathering current UI selections, building a query,
        /// executing it against the database, and showing the result.
        /// </summary>
        /// <remarks>
        private async Task RefreshData()
        {
            try
            {
                pictureBoxSpinner.Visible = true;
                pictureBoxSpinner.Dock = DockStyle.None;
                pictureBoxSpinner.BringToFront();
                pictureBoxSpinner.Update(); // Force immediate UI update
                await Task.Delay(50);

                // Declare variables to store UI selections
                string selectedStatus = "";
                DataRowView vw_chanels = null;
                DataRowView vw_playlist = null;
                string selectedSegmentType = "";

                // Retrieve current selections from UI controls (thread-safe)
                Invoke(new Action(() =>
                {
                    // Only proceed if the status dropdown is properly initialized
                    if (!dmbPreviewStatus.IsHandleCreated || dmbPreviewStatus.SelectedItem == null)
                        return;

                    // Get current selections from combo boxes
                    selectedStatus = dmbPreviewStatus.SelectedItem.ToString();
                    vw_chanels = CbChannel.SelectedItem as DataRowView;
                    vw_playlist = CbPlaylist.SelectedItem as DataRowView;
                    selectedSegmentType = CbSegment.SelectedItem?.ToString() ?? "";
                }));

                string query = "";
                string searchColumn = SearchBy == "tapeid" ? "SubclipId" : SearchBy;
                // Build the database query based on current selections (thread-safe)

                 query = await BuildQuery(selectedStatus, vw_chanels, vw_playlist, selectedSegmentType, searchColumn, txtsearch.Text);
             
                // Execute the query and get results
                //DataTable dt = General.GEtDbData(query);
                DataTable dt = await Task.Run(() => General.GEtDbData(query));
                // Show record count if data was returned
                if (dt != null && dt.Rows.Count > 0)
                {

                    PreviewList.AutoGenerateColumns = false;
                    General.PreviewData = dt;
                   

                    lbRowCount.Text = General.PreviewData.Rows.Count.ToString();
                    PreviewList.DataSource = null; // Clear previous binding
                    PreviewList.DataSource = General.PreviewData; // Rebind
                }
                else
                {
                    PreviewList.AutoGenerateColumns = false;
                    General.PreviewData = dt;
                    lbRowCount.Text = "0";
                    PreviewList.DataSource = null; // Clear previous binding
                    PreviewList.DataSource = General.PreviewData; // Rebind
                }
            }
            catch (Exception ex)
            {

            }
            finally
            {
                // Hide spinner and re-enable button
                pictureBoxSpinner.Visible = false;
              
            }
        }
        private Task<string> BuildQuery(string selectedStatus, DataRowView vw_chanels, DataRowView vw_playlist, string SegType, string searchColumn = null, string searchText = null)
        {
            bool isAllData = IsAllData;
            bool isCurrentDate = RbcurrentDate.Checked;
            bool isPlaylistSearch = vw_chanels != null && vw_playlist != null;
            //bool isPlaylistSearch = vw_chanels != null && vw_playlist != null && !isAllData;
            bool hasSearch = !string.IsNullOrWhiteSpace(searchText) && !string.IsNullOrWhiteSpace(searchColumn);

            string channelId = vw_chanels?["channelid"]?.ToString() ?? "";
            string playlistName = vw_playlist?[0]?.ToString() ?? "";

            
            const string commonColumns = @"
                    'UNREVIEWED' as validate,
                    clip.Sno,
                    clip.SubclipId AS tapeid,
                    clip.parentid,
                    clip.tcrin,
                    clip.tcrout,
                    clip.duration,
                    clip.eventname,
                    clip.SegmentDuration,
                    CASE 
                        WHEN clip.prevstatus = 'O' THEN 'OK' 
                        WHEN clip.prevstatus = 'P' THEN 'PENDING' 
                        WHEN clip.prevstatus = 'F' THEN 'FAIL' 
                        ELSE '' 
                    END AS prevstatus,
                    clip.prevuser AS user,
                    clip.prevdate,
                    clip.lastupdate,
                    clip.remarks,
                    clip.archiveflag,
                    clip.segmentno,
                    'NA' AS title,
                    'NA' AS playlistdate,
                    'NA' AS onairtime,
                    'NA' AS slno
                ";

            string searchCondition = hasSearch ? $"AND {searchColumn} LIKE '%{EscapeString(searchText)}%'" : "";
            string otherCondition = " AND parentid <> '' ";
            string orderBy = " ORDER BY parentid, segmentno ";
            string queryLimit = " LIMIT 2000";

            if (isCurrentDate)
                SearchByDate = "Today";
            else
                SearchByDate = "All";

            string dateFilter = $@"
                                AND (
                                    ('{SearchByDate}' = 'Today' 
                                        AND ingestdate >= CURDATE() 
                                        AND ingestdate < CURDATE() + INTERVAL 1 DAY
                                    )
                                    OR ('{SearchByDate}' <> 'Today')
                                )";

            // Status filter
            string statusFilter;
            switch (selectedStatus)
            {
                case "PREVIEWED": statusFilter = "prevstatus='O'"; break;
                case "PENDING": statusFilter = "prevstatus='P'"; break;
                case "FAILED": statusFilter = "prevstatus='F'"; break;
                default: statusFilter = "1=1"; break;
            }
            string query = "";
            string segment = "";

            // ---------------- CASE 1: ALL DATA ----------------
            if (isAllData && !isPlaylistSearch)
            {
                switch (SegType)
                {
                    case "SEGMENT": segment = " AND segmentno <> '' "; break;
                    case "NON SEGMENT": segment = " AND segmentno = '' "; break;
                }

                query = $@"
                    SELECT 
                {commonColumns},
                'tblclipsdetails' AS source_table,
                1 AS source_priority
            FROM tblclipsdetails clip
            WHERE {statusFilter}
              {searchCondition}
              {segment}
              {otherCondition}
              {dateFilter}
              AND (parentid, segmentno) IN (
                  SELECT parentid, segmentno
                  FROM tblclipsdetails
                  WHERE {statusFilter} AND parentid <> ''
                  GROUP BY parentid, segmentno
              )
            {orderBy}
            {queryLimit};";
            }

            // ---------------- CASE 2:PLAYLIST SUBCLIP MODE ----------------
            else if (General.SubClipMode)
            {
                switch (SegType)
                {
                    case "SEGMENT": segment = "  segmentno <> '' "; break;
                    case "NON SEGMENT": segment = "  segmentno = '' "; break;
                }

                query = $@"
                SELECT 
                FullData.*,
                eventtime AS onairtime,
                MIN(sr) AS slno
            FROM (
                SELECT 
                    'UNREVIEWED' as validate,
                    DTL.Sno,
                    ClipId.ClipId AS parentid,
                    DTL.SubClipID AS tapeid,
                    COALESCE(DTL.tcrin, ClipId.SOM) AS tcrin,
                    DTL.tcrout,
                    COALESCE(DTL.duration, ClipId.Duration) AS duration,
                    DTL.eventname,
                    DTL.SegmentDuration,
                    CASE 
                        WHEN DTL.prevstatus = 'O' THEN 'OK'
                        WHEN DTL.prevstatus = 'P' THEN 'PENDING'
                        WHEN DTL.prevstatus = 'F' THEN 'FAIL'
                        ELSE ''
                    END AS prevstatus,
                    DTL.prevuser AS user,
                    DTL.prevdate,
                    DTL.lastupdate,
                    DTL.remarks,
                    DTL.archiveflag,
                    DTL.segmentno,
                    ClipId.ChannelId,
                    ClipId.PlayListName,
                    ClipId.EventType,
                    ClipId.title,
                    DATE(ClipId.playlistdate) AS playlistdate,
                    ClipId.onairtime AS eventtime,
                    ClipId.slno AS sr
                FROM webplaylistviewer ClipId
                LEFT JOIN {General.DatabaseTableName} DTL 
                       ON ClipId.Clipid = DTL.parentid
                      AND ClipId.SubClipId = DTL.SubClipID
                      AND CAST(ClipId.Segment AS SIGNED) = CAST(DTL.segmentno AS SIGNED)
                      AND ClipId.Segment <> ''
                INNER JOIN channels c ON c.UID = ClipId.ChannelId
                WHERE ClipId.channelid = '{EscapeString(channelId)}'
                  AND ClipId.Playlistname = '{EscapeString(playlistName)}'
                  AND ClipId.EventType = 'PRI'
                  AND DTL.parentid IS NOT NULL
                  AND {statusFilter}
                  {(hasSearch ? $" AND DTL.{searchColumn} LIKE '%{EscapeString(searchText)}%'" : "")}

                UNION ALL

                SELECT 
                   'UNREVIEWED' as validate,
                    DTL.Sno,
                    ClipId.ClipId AS parentid,
                    DTL.SubClipID AS tapeid,
                    COALESCE(DTL.tcrin, ClipId.SOM) AS tcrin,
                    DTL.tcrout,
                    COALESCE(DTL.duration, ClipId.Duration) AS duration,
                    DTL.eventname,
                    DTL.SegmentDuration,
                    CASE 
                        WHEN DTL.prevstatus = 'O' THEN 'OK'
                        WHEN DTL.prevstatus = 'P' THEN 'PENDING'
                        WHEN DTL.prevstatus = 'F' THEN 'FAIL'
                        ELSE ''
                    END AS prevstatus,
                    DTL.prevuser AS user,
                    DTL.prevdate,
                    DTL.lastupdate,
                    DTL.remarks,
                    DTL.archiveflag,
                    DTL.segmentno,
                    ClipId.ChannelId,
                    ClipId.PlayListName,
                    ClipId.EventType,
                    ClipId.title,
                    DATE(ClipId.playlistdate) AS playlistdate,
                    ClipId.onairtime AS eventtime,
                    ClipId.slno AS sr
                FROM webplaylistviewer ClipId
                LEFT JOIN {General.DatabaseTableName} DTL 
                       ON ClipId.Clipid = DTL.parentid
                      AND ClipId.Segment = ''
                INNER JOIN channels c ON c.UID = ClipId.ChannelId
                WHERE ClipId.channelid = '{EscapeString(channelId)}'
                  AND ClipId.Playlistname = '{EscapeString(playlistName)}'
                  AND ClipId.EventType = 'PRI'
                  AND DTL.parentid IS NOT NULL
                  AND {statusFilter}
                  {(hasSearch ? $" AND DTL.{searchColumn} LIKE '%{EscapeString(searchText)}%'" : "")}
            ) FullData
            WHERE {segment}
            GROUP BY parentid, tapeid, segmentno
            ORDER BY parentid, segmentno
            {queryLimit};";
            }

            // ---------------- CASE 3: NORMAL PLAYLIST MODE ----------------
            else
            {
                query = $@"
                SELECT 
               'UNREVIEWED' as validate,
                DTL.Sno,
                ClipId.ClipId AS parentid,
                DTL.tapeid,
                DTL.segmentno,
                COALESCE(DTL.tcrin, ClipId.SOM) AS tcrin,
                DTL.tcrout,
                COALESCE(DTL.duration, ClipId.Duration) AS duration,
                DTL.eventname,
                DTL.SegmentDuration,
                CASE 
                    WHEN DTL.prevstatus = 'O' THEN 'OK'
                    WHEN DTL.prevstatus = 'P' THEN 'PENDING'
                    WHEN DTL.prevstatus = 'F' THEN 'FAIL'
                    ELSE ''
                END AS prevstatus,
                DTL.prevuser AS user,
                DTL.prevdate,
                DTL.lastupdate,
                DTL.remarks,
                DTL.archiveflag,
                ClipId.ChannelId,
                ClipId.PlayListName,
                ClipId.EventType,
                ClipId.title,
                DATE(ClipId.playlistdate) AS playlistdate,
                ClipId.onairtime,
                MIN(ClipId.Slno) AS slno,
                d.DeviceName
            FROM webplaylistviewer ClipId
            LEFT JOIN {General.DatabaseTableName} DTL
                   ON ClipId.Clipid = DTL.parentid
                  AND CAST(IFNULL(ClipId.Segment, '') AS SIGNED) = CAST(IFNULL(DTL.segmentno, '') AS SIGNED)
            INNER JOIN channels c ON c.UID = ClipId.ChannelId
            WHERE ClipId.channelid = '{EscapeString(channelId)}'
              AND ClipId.Playlistname = '{EscapeString(playlistName)}'
              AND ClipId.EventType = 'PRI'
              AND DTL.parentid IS NOT NULL
              AND {statusFilter}
              {(hasSearch ? $" AND DTL.{searchColumn} LIKE '%{EscapeString(searchText)}%'" : "")}
            GROUP BY parentid, tapeid, segmentno
            ORDER BY parentid, segmentno
            {queryLimit};";
            }
            return Task.FromResult(query);
        }

        public string EscapeString(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Replace("'", "''")
                       .Replace("\\", "\\\\")
                       .Replace("\"", "\\\"")
                       .Replace("\b", "\\b")
                       .Replace("\n", "\\n")
                       .Replace("\r", "\\r")
                       .Replace("\t", "\\t");
        }
        #endregion
       

        

        /// <summary>
        /// Initializes and configures the DataGridView (PreviewList) for displaying preview data.
        /// This method sets up column definitions, enables performance optimizations,
        /// and wires up event handlers required for VirtualMode operation.
        /// </summary>
        public void LoadList()
        {
            try
            {

                PreviewList.AutoGenerateColumns = false;
                PreviewList.VirtualMode = true;

                // Enable double buffering for smooth scroll
                PreviewList.DoubleBuffered(true);

                PreviewList.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                PreviewList.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

                PreviewList.RowHeadersVisible = false;

                PreviewList.Columns.Clear();

                // Internal column names (bound to data source field names).
                string[] columnNames = {
                                        "validate", "Sno", "tapeid", "parentid", "tcrin", "tcrout","segmentno", "duration",  "SegmentDuration",
                                        "prevstatus", "user", "prevdate", "lastupdate", "remarks", "archiveflag", "eventname",
                                        "title", "playlistdate", "onairtime", "mediainfo"
                                    };
               // Display headers shown to the user.
                string[] headers = {
                                    "Validate", "Sr No", "Tape ID", "Parent ID", "TCR In", "TCR Out","Segment No", "Duration",  "Seg Duration",
                                    "Preview Status", "User", "Preview Date", "Last Update", "Remarks", "Archive Flag", "Event Name",
                                    "Title", "Playlist Date", "On Air Time", "Media Details"
                                };

                for (int i = 0; i < columnNames.Length; i++)
                {
                    var col = new DataGridViewTextBoxColumn()
                    {
                        Name = columnNames[i],
                        HeaderText = headers[i],
                        DataPropertyName = columnNames[i],
                        Width = 120
                    };
                    PreviewList.Columns.Add(col);
                }

                

                foreach (DataGridViewColumn col in PreviewList.Columns)
                {
                    col.DataPropertyName = col.Name;
                }

                
                // CellValueNeeded event
                PreviewList.CellValueNeeded += PreviewList_CellValueNeeded;
                PreviewList.CellFormatting += PreviewList_CellFormatting;

            }
            catch (Exception)
            {

                
            }


        }


        private void PreviewList_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            if (General.PreviewData != null)
            {
                e.Value = General.PreviewData.Rows[e.RowIndex][e.ColumnIndex];
            }
        }

        private void PreviewList_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (General.PreviewData == null || e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (PreviewList.Columns[e.ColumnIndex].Name == "tcrout" && string.IsNullOrEmpty(e.Value.ToString()))
            {
                string tcrin = General.PreviewData.Rows[e.RowIndex]["tcrin"]?.ToString();
                string SegmentDuration = General.PreviewData.Rows[e.RowIndex]["SegmentDuration"]?.ToString();
                string tcrout =General.GetTimeFromFrame(General.GetFrameFromTime(tcrin + "") + General.GetFrameFromTime(SegmentDuration + ""));
                var frame = General.GetFrameFromTime(tcrout);
                if(frame > 0)
                {
                    e.Value = tcrout;
                    e.FormattingApplied = true;
                }
                else
                {
                    e.Value = "00:00:00:00";
                    e.FormattingApplied = true;
                }
               
            }
            // Check if this is the PrevStatus column
            if (PreviewList.Columns[e.ColumnIndex].Name == "prevstatus")
            {
                if (e.RowIndex >= General.PreviewData.Rows.Count)
                    return; // no row in DataTable for this grid row

                string value = General.PreviewData.Rows[e.RowIndex]["prevstatus"]?.ToString();
               

                if (value == "OK")
                {
                   // e.CellStyle.BackColor = System.Drawing.Color.LightGreen;
                    e.CellStyle.ForeColor = System.Drawing.Color.LightGreen;
                }
                else if (value == "PENDING")
                {
                    //e.CellStyle.BackColor = System.Drawing.Color.DarkGray;
                    e.Value = "PENDING";
                    e.CellStyle.ForeColor = System.Drawing.Color.Yellow;
                }
                else if (value == "FAIL")
                {
                    //e.CellStyle.BackColor = System.Drawing.Color.LightCoral;
                    e.Value = "FAILED";
                    e.CellStyle.ForeColor = System.Drawing.Color.Red;
                }
                else
                {
                    // Default
                    //e.CellStyle.BackColor = System.Drawing.Color.DarkGray;
                    e.Value = "PENDING";
                    e.CellStyle.ForeColor = System.Drawing.Color.Orange;
                }
            }

            if (PreviewList.Columns[e.ColumnIndex].Name == "validate")
            {
                if (e.RowIndex >= General.PreviewData.Rows.Count)
                    return; 

                string value = General.PreviewData.Rows[e.RowIndex]["validate"]?.ToString();

                if (value == "UNREVIEWED")
                {
                    e.CellStyle.ForeColor = System.Drawing.Color.Yellow;
                }
                else if (value == "PASS")
                {
                    e.CellStyle.ForeColor = System.Drawing.Color.LightGreen;
                }
                else if (value == "FILE NOT FOUND")
                {
                    e.CellStyle.ForeColor = System.Drawing.Color.Orange;
                }
                else
                {
                    e.CellStyle.ForeColor = System.Drawing.Color.Red;
                }
                
            }
        }

        private void btnValidate_Click(object sender, EventArgs e)
        {
            Button btn = sender as Button;

            if (!General.IsValidateProcessRunning)
            {
                // Currently ON → Turn OFF
                btn.Image = Image.FromFile("Images\\shieldy.png");
                General.IsValidateProcessRunning = true;
                lbFileValidate.Text = "File Validation in Process ...";
                lbFileValidate.ForeColor = Color.White;
                lbFileValidate.Visible = true;
                picload.Visible = true;
                this.Refresh();


                Task.Run(() => General.CheckPreviewFile());
                Task.Run(() => GetValidateState());
            }
        }

       public void GetValidateState()
        {
            try
            {
                while(true)
                {
                    if(General.IsValidateProcessRunning == false)
                    {
                        PreviewList.Invoke(new Action(() => PreviewList.Refresh()));
                        
                        btnValidate.Invoke(new Action(() => btnValidate.Image = Image.FromFile("Images\\shieldg.png"))); 
                        picload.Invoke(new Action(() =>  picload.Visible = false));

                        lbFileValidate.Invoke(new Action(() => {
                            lbFileValidate.Text = "File Validation Complete";
                            lbFileValidate.ForeColor = Color.Green;

                        }));
                        
                        Thread.Sleep(20000);
                                                
                        lbFileValidate.Invoke(new Action(() => lbFileValidate.Visible = false));
                        break;
                    }
                    else
                    {
                        PreviewList.Invoke(new Action(() => PreviewList.Refresh()));
                    }
                    Thread.Sleep(1000);
                }
            }
            catch (Exception)
            {

                throw;
            }
        }

        private void PreviewList_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {

            if (e.RowIndex >= 0)
            {
                // Get the full row
                DataGridViewRow PreviewRow = PreviewList.Rows[e.RowIndex];

                string FileName = PreviewRow.Cells["parentid"].Value.ToString();
                string TapeID = PreviewRow.Cells["tapeid"].Value.ToString();
                string SegNo = PreviewRow.Cells["segmentNo"].Value.ToString();
                string SOM = PreviewRow.Cells["tcrin"].Value.ToString();
                string Duration = PreviewRow.Cells["duration"].Value.ToString();
                string InventoryState = PreviewRow.Cells["validate"].Value.ToString();


                if (InventoryState.ToUpper() != "PASS" && InventoryState.ToUpper() != "UNREVIEWED")
                {
                    switch (InventoryState.ToUpper())
                    {
                        case "FILE NOT FOUND":
                            MessageBox.Show("File Not Found...", "CloudX Turbo Preview", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            break;
                        default:
                            MessageBox.Show("Issue in Media File...", "CloudX Turbo Preview", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            break;
                    }
                    return;
                }
               


                string MetaData = PreviewRow.Cells["mediainfo"].Value.ToString();
                string Title = PreviewRow.Cells["title"].Value.ToString();
                string SegmentDuration = PreviewRow.Cells["segmentduration"].Value.ToString();
                string SrNo = PreviewRow.Cells["sno"].Value.ToString();



                // Get the DataTable from DataGridView
                DataTable dt = DataGridViewToDataTable(PreviewList);

                var filteredRows = dt.AsEnumerable().Where(r => r.Field<string>("ParentID") == FileName)
                                                  .OrderBy(r =>
                                                     {
                                                         int num;
                                                         return int.TryParse(r.Field<string>("segmentno"), out num) ? num : int.MaxValue;
                                                     }).ToList();


                if (filteredRows.Any())
                {
                    dt = filteredRows.CopyToDataTable();
                }
                else
                {
                    MessageBox.Show("No common ParentIDs found.");
                }
                //
                PreviewPlayer ObjPreview = new PreviewPlayer(FileName, TapeID, SegNo, SOM, Duration, InventoryState, SrNo, SegmentDuration,dt,MetaData, Title);
                ObjPreview.ShowDialog();
            }

            //LoadFormInPanel(ObjPreview);
        }

        private DataTable DataGridViewToDataTable(DataGridView dgv)
        {
            DataTable dt = new DataTable();

            // Create columns from DataGridView
            foreach (DataGridViewColumn column in dgv.Columns)
            {
                if (column.Visible) // Optional: only include visible columns
                    dt.Columns.Add(column.Name, typeof(string)); // Store as string to avoid type issues
            }

            // Add rows from DataGridView
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (!row.IsNewRow) // Skip the new row placeholder
                {
                    DataRow dr = dt.NewRow();
                    foreach (DataGridViewColumn column in dgv.Columns)
                    {
                        if (column.Visible) // Optional: only include visible columns
                            dr[column.Name] = row.Cells[column.Name].Value ?? DBNull.Value;
                    }
                    dt.Rows.Add(dr);
                }
            }

            return dt;
        }


        #region Filter Event
        private void dmbPreviewStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            LoadData(sender, e);
        }

        private void CbSegment_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            LoadData(sender, e);
        }

        private async void CbChannel_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            if (CbChannel.SelectedItem != null)
            {
                DataRowView Dr = (DataRowView)CbChannel.SelectedItem;
                await BindPlaylistName(Dr["ChannelId"].ToString(), dateTimeStart.Value.ToString("yyyy-MM-dd"), dateTimeEnd.Value.ToString("yyyy-MM-dd"));
            }
            
        }

        private void CbPlaylist_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            LoadData(sender, e);

        }

        private void RbDateFilter_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;

            RadioButton rb = sender as RadioButton;
            if (rb != null && rb.Checked)
            {
                LoadData(sender, e);
            }
        }

        private void RbAllDate_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            LoadData(sender, e);
        }

        private void RbcurrentDate_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;

            LoadData(sender, e);
        }

        private void RbParentid_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            SearchBy = "parentid";
            LoadData(sender, e);
        }

        private void RbTapeid_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            SearchBy = "tapeid";
            LoadData(sender, e);
        }
        private async void dateTimeStart_CloseUp(object sender, EventArgs e)
        {
            if (_isInitializing) return;

            DataRowView dr = CbChannel.SelectedItem as DataRowView;
            if (dr == null) return;

            try
            {
                CbPlaylist.Enabled = false;

                string channelId = dr["ChannelId"].ToString();
                string startDate = dateTimeStart.Value.ToString("yyyy-MM-dd");
                string endDate = dateTimeEnd.Value.ToString("yyyy-MM-dd");

                await BindPlaylistName(channelId, startDate, endDate);
            }
            finally
            {
                CbPlaylist.Enabled = true;
            }
        }
        private async void dateTimeEnd_CloseUp(object sender, EventArgs e)
        {
            if (_isInitializing) return;

            DataRowView dr = CbChannel.SelectedItem as DataRowView;
            if (dr == null) return;

            try
            {
                CbPlaylist.Enabled = false;

                string channelId = dr["ChannelId"].ToString();
                string startDate = dateTimeStart.Value.ToString("yyyy-MM-dd");
                string endDate = dateTimeEnd.Value.ToString("yyyy-MM-dd");

                await BindPlaylistName(channelId, startDate, endDate);
            }
            finally
            {
                CbPlaylist.Enabled = true;
            }
        }
        private void txtsearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (_isInitializing) return;
                LoadData(sender, e);
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent beep
            }
        }
        #endregion
        
    }

    public static class ControlExtensions
    {
        public static void DoubleBuffered(this Control control, bool enable)
        {
            var prop = typeof(Control).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            prop?.SetValue(control, enable, null);
        }
    }
}
