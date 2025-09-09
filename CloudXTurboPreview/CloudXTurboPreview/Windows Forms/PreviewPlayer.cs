using MFORMATSLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using eMFCC = MFORMATSLib.eMFCC;
using eMFrameFlags = MFORMATSLib.eMFrameFlags;
using eMVideoFormat = MFORMATSLib.eMVideoFormat;
using M_AV_PROPS = MFORMATSLib.M_AV_PROPS;
using M_TIME = MFORMATSLib.M_TIME;

namespace CloudXTurboPreview
{
    public partial class PreviewPlayer : Form
    {
        int StatusCounter = 0;
        string PlaylistSOM = "00:00:00:00";
        string PlaylistSegmentNo = "";
        string PlaylistDuration = "00:00:00:00";
        string PlaylistSegmentDuration = "00:00:00:00";
        string PlaylistSRNO = "0";
        DataTable PlaylistDT;
        //For Video Frame
        MFFrame VideoFrame = null;

        //
        string RunningState = "FORWARD";


        //for get current duration
        double CrntDuration = 0;

        private Thread AutomationThread;
        //Working thread//Working thread
        private CancellationTokenSource cancelSource;

        string FileMediaInfo = "";
        public PreviewPlayer(string FileName, string TapeID, string SegNo, string SOM, string Duration, string InventoryState, string SrNo, string SegmentDuration, DataTable dt, string MetaData, string Title)
        {
            InitializeComponent();

            lbInventory.Text = FileName;
            lbTapeSeg.Text = TapeID + "\n" + SegNo;
            lbSOMDuration.Text = SOM + "\n" + Duration;
            lbInventoryState.Text = InventoryState;

            bool IsVerified = false;
            if (lbInventoryState.Text.ToUpper() == "PASS" || lbInventoryState.Text.ToUpper() == "UNREVIEWED")
            {
                switch (lbInventoryState.Text.ToUpper())
                {
                    case "UNREVIEWED":
                        IsVerified = false;
                        break;
                    case "PASS":
                        IsVerified = true;
                        break;
                }
            }
            





            PlaylistSOM = SOM;
            PlaylistSegmentNo = SegNo;
            PlaylistDuration = Duration;
            PlaylistSegmentDuration = SegmentDuration;
            PlaylistSRNO = SrNo;
            PlaylistDT = dt.Copy();





            //Fill the segment grid
            if (dt.Rows.Count > 1)
            {

                PreviewList.AutoGenerateColumns = false;
                PreviewList.VirtualMode = true;

                // Enable double buffering for smooth scroll
                PreviewList.DoubleBuffered(true);

                PreviewList.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                PreviewList.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

                PreviewList.RowHeadersVisible = false;

                // CellValueNeeded event
                PreviewList.CellValueNeeded += PreviewList_CellValueNeeded;
                PreviewList.CellFormatting += PreviewList_CellFormatting;
            
                // Storage for data
                List<object[]> previewData = new List<object[]>();

                // Fill from dt
                foreach (DataRow row in dt.Rows)
                {
                    previewData.Add(new object[]
                    {
        row["segmentno"],
        row["parentid"],
        row["tcrin"],
        row["tcrout"],
        row["duration"],
        row["segmentduration"],
        row["prevstatus"],
        row["remarks"]
                    });
                }

                // Set row count
                PreviewList.RowCount = previewData.Count;

                // Handle event
                PreviewList.CellValueNeeded += (s, e) =>
                {
                    e.Value = previewData[e.RowIndex][e.ColumnIndex];
                };
                
            } 
           

            Tip.SetToolTip(lbMetaData, MetaData);
            lbTitle.Text = Title;

            if (lbInventoryState.Text.ToUpper() == "PASS")
            {
                lbInventoryState.ForeColor = Color.Green;
            }
            else
            {
                lbInventoryState.ForeColor = Color.DarkRed;
            }


            

            General.Log(" [ClassChannels](Server_Ready), START SEARCH IN LOCAL");
            string extension = GetFileExtension(FileName, General.ClipPath, "NACK");
            if (extension == "NACK")
            {
                General.Log(" [ClassChannels](Server_Ready), ID NOT FOUND IN LOCAL, START SEARCH IN NAS");
                extension = GetFileExtension(FileName, General.BackupClipPath, "NACK");
                if (extension == "NACK")
                {

                    FileName = null;
                    General.Log(" [ClassChannels](Server_Ready), CRITICAL - FILE NOT FOUND IN ANY LOCATION");
                    // return false;
                }
                else
                {
                    FileName = Path.Combine(General.BackupClipPath, FileName + extension);
                    General.Log($" [ClassChannels](Server_Ready), CUE SET FROM NAS, FILE PATH: {FileName}");
                }
            }
            else
            {
                FileName = Path.Combine(General.ClipPath, FileName + extension);
                General.Log($" [ClassChannels](Server_Ready), CUE SET FROM LOCAL, FILE PATH: {FileName}");
            }



            FillVideoFormats();


            lock (m_objLock) // For preview access from worker thread
            {
                if (FileName != null)
                {
                    if (LoadPreviewFile(FileName,IsVerified))
                    {
                        pause();
                       
                        rewindToStart();
                      
                        GC.Collect();

                        

                        // Create thread worker
                        if (AutomationThread == null || !AutomationThread.IsAlive)
                        {
                            cancelSource = new CancellationTokenSource();
                            AutomationThread = new Thread(() => thread_DoWork(cancelSource.Token));
                            AutomationThread.Name = "thread_DoWork";
                        }
                        if (AutomationThread.ThreadState == ThreadState.Unstarted)
                            AutomationThread.Start();

                    }
                }
            }
          //  mAudioMeter.ChannelsUpdated += MAudioMeter1_ChannelsUpdated;

        }




        //public async Task CheckPreviewFileAsync(string FileWithPath)
        //{
        //    try
        //    {
        //        //process strat varriable declaration
        //        string FileMediaInfo = "";
        //        bool IsValidFile = false;
        //        string FileStatus = "FILE NOT FOUND";

                   
        //            //if available then start the process
        //            if (FileWithPath != null)
        //            {
        //            //check the file validity with FFMPEG 
        //            //IsValidFile = Task.Run(() => await General.CheckWithFFMPEG(FileWithPath));

        //            bool IsValidFile = await General.CheckWithFFMPEG(FileWithPath);
        //            if (IsValidFile)
        //            {
        //                //check the file validity with Mediainfo 
        //                FileMediaInfo = General.GetGeneralParameter(FileWithPath, "error");
        //                if (FileMediaInfo.ToString().Contains("errors"))
        //                {
        //                    // MediaInfo validation failed
        //                    IsValidFile = false;
        //                    FileMediaInfo = "";
        //                    FileStatus = "MEDIA INFO ERROR";
        //                }
        //                else
        //                {
        //                    // FFmpeg & MediaInfo validation passed
        //                    IsValidFile = true;
        //                    FileStatus = "PASS";
        //                    if (General.IsValidateFromMedialooks)
        //                    {
        //                        //Check with Medialooks SDK
        //                        string ActualSOM = "";
        //                        string ActualDuration = "";
        //                        try
        //                        {
        //                            //Get the start timecode SOM
        //                            (General.PreviewReader as IMFProps).PropsGet("info::start_timecode", out ActualSOM);

        //                            //Get the actual duration
        //                            General.PreviewReader.PropsGet("info::duration", out ActualDuration);

        //                            //convert second to hour minute sec
        //                            TimeSpan ts_dur = TimeSpan.FromSeconds(Convert.ToDouble(ActualDuration));

        //                            //get duration in string format 
        //                            ActualDuration = ts_dur.Hours.ToString("00") + ":" + ts_dur.Minutes.ToString("00") + ":" + ts_dur.Seconds.ToString("00") + ":" + (ts_dur.Milliseconds / 40).ToString("00");

        //                            if ((ActualSOM == PlaylistSOM) && (Math.Abs(GetFrameFromTime(ActualDuration) - GetFrameFromTime(PlaylistDuration)) > 24))
        //                            {
        //                                // FFmpeg & MediaInfo validation passed
        //                                IsValidFile = true;
        //                                FileStatus = "PASS";
        //                            }
        //                            else
        //                            {
        //                                // FFmpeg & MediaInfo validation passed
        //                                IsValidFile = true;
        //                                FileStatus = "FILE MISMATCH ERROR";
        //                            }
        //                        }
        //                        catch (Exception)
        //                        {
        //                            ActualSOM = "00:00:00:00";
        //                            ActualDuration = "0";
        //                        }
        //                    }
        //                }
        //            }
        //            else
        //            {
        //                // FFmpeg validation failed
        //                FileStatus = "FFPROBE ERROR";

        //            }
        //            }


        //            // Update the PreviewData table with validation result
        //            if (IsValidFile)
        //            {
        //               // PreviewData.AsEnumerable().Where(r => r.Field<string>("ParentID") == NewRow.ParentID).ToList().ForEach(r => { r.SetField("Validate", FileStatus); r.SetField("mediainfo", FileMediaInfo); });
        //            }
        //            else
        //            {
        //                //PreviewData.AsEnumerable().Where(r => r.Field<string>("ParentID") == NewRow.ParentID).ToList().ForEach(r => r.SetField("Validate", FileStatus));
        //            }

        //    }
        //    catch (Exception Ex)
        //    {
               
        //    }

        //}

        public static long GetFrameFromTime(string timecode)
        {
            if (string.IsNullOrWhiteSpace(timecode))
                return -1;
            try
            {
                var parts = timecode.Split(':');
                if (parts.Length != 4)
                    return -1;

                int hours = int.Parse(parts[0]);
                int minutes = int.Parse(parts[1]);
                int seconds = int.Parse(parts[2]);
                int frames = int.Parse(parts[3]);

                return hours * 60 * 60 * 25 + minutes * 60 * 25 + seconds * 25 + frames;
            }
            catch { return -1; }
        }


        private void PreviewList_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
                e.Value = PlaylistDT.Rows[e.RowIndex][e.ColumnIndex];

        }

        private void PreviewList_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            // Check if this is the PrevStatus column
            if (PreviewList.Columns[e.ColumnIndex].Name == "prevstatus")
            {
                string value = PlaylistDT.Rows[e.RowIndex]["prevstatus"]?.ToString();

                if (value == "OK")
                {
                    // e.CellStyle.BackColor = System.Drawing.Color.LightGreen;
                    e.CellStyle.ForeColor = System.Drawing.Color.LightGreen;
                }
                else if (value == "Pending")
                {
                    //e.CellStyle.BackColor = System.Drawing.Color.DarkGray;
                    e.Value = "PENDING";
                    e.CellStyle.ForeColor = System.Drawing.Color.Yellow;
                }
                else if (value == "Failed")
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

           
        }


        private void thread_DoWork(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                if (NextFrame() == false) return;
            }
        }

        private bool NextFrame()
        {
            // Get request pos and set pause and reverse flags
            double dblRequest = -1.0;
            string strParams = string.Empty;

            // Update player state
            lock (General.m_playerState.stateLock)
            {
                if (General.m_playerState.state == General.eState.eST_Pause)
                    strParams = " pause=true";
                else if (General.m_playerState.state == General.eState.eST_PlayRev || General.m_playerState.state == General.eState.eST_StepRev)
                    strParams = " reverse=true";

                // Update player state
                if (General.m_playerState.state == General.eState.eST_StepFwd || General.m_playerState.state == General.eState.eST_StepRev)
                {
                    // Pause on next iteration - because single frame was requested
                    General.m_playerState.state = General.eState.eST_Pause;
                }

                dblRequest = General.m_playerState.dblFrameRequest;
                General.m_playerState.dblFrameRequest = -1;

                strParams += $" rate={General.m_playerState.dblRate}";
            }


            // Next frame cycle:
            // Get frame from reader and send to preview
            // Note: Preview keep frame according to frame time 

            VideoFrame = null;
            lock (m_objLock) // For prevent reader replace in OpenFile() and overlay change
            {
                // Get next frame or frame by position
                // -1 as first parameter means "give me next frame", -5 means "give me next next 5th frame" etc,
                // this works accordingly when the reverse=true parameter is set.
                // positive values are uninterpreted as "give me frame at position"
                try
                {
                    if (General.PreviewReader != null)
                        General.PreviewReader.SourceFrameConvertedGetByTime(ref General.M_AvProps, dblRequest, -1, out VideoFrame, strParams);
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show("Error occurs during file decoding:\n\n" + ex.Message, General.m_playerState.strFileName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }

            if (VideoFrame == null)
            {
                Thread.Sleep(5);
                return true;
            }

            try
            {
                // Get frame timings
                VideoFrame.MFTimeGet(out mTime);

                if (mTime.tcFrame.nExtraCounter >= ((General.m_playerState.dblDuration * 25)-25))
                {
                    General.m_playerState.dblRate = 1.0;
                }

                if (mTime.tcFrame.nExtraCounter == 0 && General.m_playerState.state == General.eState.eST_PlayRev)
                {
                    pause();
                }


                string dblDur = "00:00:00:00";
                General.PreviewReader.PropsGet("info::duration",out dblDur);
                if (General.m_playerState.dblDuration != Convert.ToDouble(dblDur))
                    General.m_playerState.dblDuration = Convert.ToDouble(dblDur);

                // Send frame to Renderer
                if (VideoFrame != null)
                {
                    SetPreviewFrame();
                }

                //Release frame - DO NOT FORGOT TO DO THIS !!!
                releaseComObj(VideoFrame);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error occurs during frame processing:\n\n" + ex.Message, General.m_playerState.strFileName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Check for the last frame
            // if ((mTime.eFFlags & eMFrameFlags.eMFF_Last) != 0)
            if (mTime.tcFrame.nExtraCounter == (General.m_playerState.dblDuration*25))
            {
                lock (General.m_playerState.stateLock)
                {
                    // Pause playback at the end of the file if loop is disabled
                    if (!General.m_playerState.bLoop)
                        pause();

                    if (General.m_playerState.state == General.eState.eST_PlayRev)
                    {
                        // Rewind to end in case of reverse playback
                        rewindToEnd();
                    }
                    else if (General.m_playerState.state == General.eState.eST_PlayFwd)
                    {
                        // Rewind to start in case of direct playback
                        rewindToStart();
                    }
                }
            }

            return true;
        }


        private void releaseComObj(object comObj)
        {
            if (comObj != null)
                Marshal.ReleaseComObject(comObj);
        }


        private string GetFileExtension(string fileName, string filePath, string defaultExtension)
        {
            try
            {
                var supportedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".VOB", ".MTS", ".AMV", ".MPEG", ".MOV", ".3GP", ".FLV", ".MPG", ".MP4",
                    ".WMV", ".AVI", ".MKV", ".TS", ".DV", ".MXF"
                };

                string searchPattern = fileName.Trim() + ".*";
                var files = Directory.GetFiles(filePath, searchPattern);

                foreach (var file in files)
                {
                    string upperFile = file.ToUpperInvariant();
                    string extension = Path.GetExtension(file);

                    if (extension.Equals(".MXF", StringComparison.OrdinalIgnoreCase))
                    {
                        // Skip if it is .MXF.IDX
                        if (!upperFile.EndsWith(".MXF.IDX"))
                            return extension;
                    }
                    else if (supportedExtensions.Contains(extension))
                    {
                        return extension;
                    }
                }

                return defaultExtension;
            }
            catch
            {
                return defaultExtension;
            }
        }

        private M_TIME mTime;

        private Object m_objLock = new Object();

        public void PreviewPlayer_Load(object sender, EventArgs e)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            CheckForIllegalCrossThreadCalls = false;
            
        }


        private void FillVideoFormats()
        {
            comboBoxVideoFormat.Items.Clear();

            foreach (eMVideoFormat videoFormats in Enum.GetValues(typeof(eMVideoFormat)))
            {
                if (!videoFormats.ToString().Contains("3D"))
                    comboBoxVideoFormat.Items.Add(videoFormats);
                if ((eMVideoFormat)Enum.Parse(typeof(eMVideoFormat), General.PreviewDefaultOutputFormat) == videoFormats)
                {
                    comboBoxVideoFormat.SelectedIndex = ((int)videoFormats);
                }
            }
        }



        public bool LoadPreviewFile(string FilePath,bool IsVerified)
        {
            try
            {
                General.PreviewReader.ReaderOpen(FilePath, "");

                (General.PreviewReader as IMFProps).PropsSet("audio_track", "all");

                if(IsVerified)
                {
                    //CheckPreviewFile();
                }

                //Get file duration
                General.PreviewReader.ReaderDurationGet(out General.m_playerState.dblDuration);
                General.m_playerState.strFileName = FilePath;

                FileMediaInfo = General.GetGeneralParameter(FilePath, "");
                labelStatus.Text= GetVideoData(FileMediaInfo);

                lbTracks.Text=GetAudioTracks(FileMediaInfo);
                lbInventoryPath.Text = FilePath;
                return true;
            }
            catch (Exception Ex)
            {
                return false;
            }
        }

        private void SetPreviewFrame()
        {
            lock (m_objLock)
            {
                try
                {
                    //MASTER OUT
                    if (General.IsPreviewNDIOut)
                    {
                        try
                        {
                            General.NDIRendererOut.ReceiverFramePut(VideoFrame, -1, "");
                        }
                        catch { }
                    }

                    if (General.IsPreviewSDIOut)
                    {
                        try
                        {
                            General.SDIRendererOut.ReceiverFramePut(VideoFrame, -1, "");
                        }
                        catch
                        { }
                    }
                }
                catch (Exception Ex)
                {
                    General.Log("[ClassRenderer](SetPreviewFrame) Error in Operation : " + Ex.Message.ToString());
                }
            }
        }

        public string GetAudioTracks(string FileMediainfo)
        {
            try
            {
                string[] lines = FileMediainfo.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None); ; // Replace with actual path

                List<string> audioFormats = new List<string>();
                bool foundAudioTrack = false;

                foreach (string line in lines)
                {
                    string trimmedLine = line.Trim();

                    // Detect start of audio track block
                    if (trimmedLine.StartsWith("Audio #") || trimmedLine.StartsWith("Audio Track #"))
                    {
                        foundAudioTrack = true;
                        continue;
                    }

                    // If we found audio track, now look for Format
                    if (foundAudioTrack && trimmedLine.StartsWith("Format"))
                    {
                        string[] parts = trimmedLine.Split(':');
                        if (parts.Length > 1)
                        {
                            audioFormats.Add(parts[1].Trim());
                        }

                        // Reset flag for next track
                        foundAudioTrack = false;
                    }
                }
                string TrackInfo = "";
                Console.WriteLine("Number of Audio Tracks: " + audioFormats.Count);
                for (int i = 0; i < audioFormats.Count; i++)
                {
                    if (i < 12)
                    {
                        TrackInfo += $"TRACK #{i + 1}  : {audioFormats[i]}\n";
                    }
                }
                return TrackInfo;
            }
            catch (Exception)
            {

                throw;
            }
        }


        public string GetVideoData(string FileMediainfo)
        {
            try
            {
                string[] lines = FileMediainfo.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None); ; // Replace with actual path

                bool IsFormatDone = true;
             
                string TrackInfo = "";
                foreach (string line in lines)
                {
                    string trimmedLine = line.Trim();

                    // Detect start of audio track block
                    if (trimmedLine.StartsWith("Format") && IsFormatDone)
                    {
                        string[] parts = trimmedLine.Split(':');
                        if (parts.Length > 1)
                        {
                            TrackInfo += $": {parts[1].Trim()}\n";
                            
                        }
                        IsFormatDone = false;
                        continue;
                    }

                    // Detect start of audio track block
                    if (trimmedLine.StartsWith("File size"))
                    {
                        string[] parts = trimmedLine.Split(':');
                        if (parts.Length > 1)
                        {
                            TrackInfo += $": {parts[1].Trim()}\n";
                            
                        }

                        continue;
                    }


                    // If we found audio track, now look for Format
                    if (trimmedLine.StartsWith("Overall bit rate"))
                    {
                        string[] parts = trimmedLine.Split(':');
                        if (parts.Length > 1)
                        {
                            TrackInfo += $": {parts[1].Trim()}\n";
                        }

                        continue;
                    }


                    // If we found audio track, now look for Format
                    if (trimmedLine.StartsWith("Width"))
                    {
                        string[] parts = trimmedLine.Split(':');
                        if (parts.Length > 1)
                        {
                            TrackInfo += $": {parts[1].Trim().Replace("pixels","").Replace(" ", "")}";
                        }

                        continue;
                    }
                    // If we found audio track, now look for Format
                    if (trimmedLine.StartsWith("Height"))
                    {
                        string[] parts = trimmedLine.Split(':');
                        if (parts.Length > 1)
                        {
                            TrackInfo += $" X {parts[1].Trim().Replace("pixels", "").Replace(" ", "")}\n";
                        }

                        continue;
                    }

                    // If we found audio track, now look for Format
                    if (trimmedLine.StartsWith("Time code of first frame"))
                    {
                        string[] parts = trimmedLine.Split(':');
                        if (parts.Length > 1)
                        {
                            TrackInfo += $": {parts[1].Trim()}:{parts[2].Trim()}:{parts[3].Trim()}:{parts[4].Trim()}";
                        }

                        break;
                    }
                }
               
                return TrackInfo;
            }
            catch (Exception)
            {

                throw;
            }
        }

        private void CBMultiSegement_CheckedChanged(object sender, EventArgs e)
        {
            if(CBMultiSegement.Checked)
            {
                panelMultiSegList.Visible = true;
            }
            else
            {
                panelMultiSegList.Visible = false;
            }
        }






        #region "USER INTERFACE UPDATE"

        //Update the 
        private void UpdatePreviewUI(M_TIME mTime)
        {
            try
            {
                //double dblPos = (double)mTime.rtStartTime / 10000000;
                double dblPos = (double)mTime.tcFrame.nExtraCounter / 25;
                labelPos.Width = (int)((trackBarSeek.Width - 16) * dblPos / General.m_playerState.dblDuration);
                lbPercentage.Text = "Complete Viewing " + Convert.ToInt32((((double)mTime.tcFrame.nExtraCounter / (Convert.ToDouble(General.m_playerState.dblDuration) * 25)) * 100)).ToString() + " %";
                // Update fps
                //string strFPS;
                //((IMFProps)General.PreviewReader).PropsGet("stat", out strFPS);

                //labelStatus.Text = "\nInventory FPS  : " + strFPS
                //                 + "\nFile Play Rate : " + General.m_playerState.dblRate
                //                 + "\nDecoding Mode  : " + (String.IsNullOrEmpty(strHWAcc) ? "CPU" : strHWAcc);

                // lbTimer.Text = ConvertToTimeWithFrames((secTime2DTime(dblPos)).ToString("HH:mm:ss.fff"));

                lbDLBRate.Text = "Speed : " + General.m_playerState.dblRate + "X";
                UpdateTimeLabels(ConvertToTimeWithFrames((secTime2DTime(dblPos)).ToString("HH:mm:ss.fff")));

                if (StatusCounter > 0)
                {
                    StatusCounter -= 1;
                }
                else
                {
                    UpdateStatus(General.m_playerState.state.ToString().Replace("eST_", ""));
                }
            }
            catch (Exception)
            {


            }
        }

        private DateTime secTime2DTime(double dblTime)
        {
            DateTime res = new DateTime();
            // Convert time in seconds to DateTime            
            res = res.AddMilliseconds(Math.Abs(dblTime) * 1000);
            return res;
        }

        private string ConvertToTimeWithFrames(string timeWithMilliseconds)
        {
            // Parse the input time string
            if (!TimeSpan.TryParseExact(timeWithMilliseconds, @"hh\:mm\:ss\.fff", null, out TimeSpan timeSpan))
                throw new FormatException("Invalid time format. Expected format: HH:mm:ss.fff");

            // Calculate frame number from milliseconds
            double milliseconds = timeSpan.Milliseconds;
            int frame = (int)Math.Round(milliseconds * 25.0 / 1000.0);

            // Clamp frame value to max 24
            if (frame >= 25)
            {
                frame = 24;
            }

            // Return the time in HH:mm:ss:ff format
            return string.Format("{0:D2}:{1:D2}:{2:D2}:{3:D2}",
                                 timeSpan.Hours,
                                 timeSpan.Minutes,
                                 timeSpan.Seconds,
                                 frame);
        }

        private void UpdateTimeLabels(string timeStr)
        {
            // Validate format length "HH:mm:ss:ff" = 11 characters
            if (timeStr.Length != 11 || timeStr[2] != ':' || timeStr[5] != ':' || timeStr[8] != ':')
                throw new FormatException("Invalid time format. Expected format: HH:mm:ss:ff");

            // Parse components
            string hour = timeStr.Substring(0, 2);
            string minute = timeStr.Substring(3, 2);
            string second = timeStr.Substring(6, 2);
            string frame = timeStr.Substring(9, 2);

            // Update Hour Labels
            HourTen.Text = hour[0].ToString();
            HourOne.Text = hour[1].ToString();

            // Update Minute Labels
            MinTen.Text = minute[0].ToString();
            MinOne.Text = minute[1].ToString();

            // Update Second Labels
            SecTen.Text = second[0].ToString();
            SecOne.Text = second[1].ToString();

            // Update Frame Labels
            FrameTen.Text = frame[0].ToString();
            FrameOne.Text = frame[1].ToString();
        }

        private void TimerUpdatePreviewData_Tick(object sender, EventArgs e)
        {
            UpdatePreviewUI(mTime);
        }

        public void UpdateStatus(string Comment, string Type="DEFAULT")
        {
            switch (Type.ToUpper())
            {
                case "ERROR":
                    lbStatus.ForeColor = Color.Red;
                    break;

                case "INFO":
                    lbStatus.ForeColor = Color.Yellow;
                    break;

                default:
                    // Optional: handle unknown types
                    lbStatus.ForeColor = Color.LightGray;
                    break;
            }
            lbStatus.Text = Comment;
            StatusCounter = 600;
        }

        #endregion


        #region "PLAY CONTROLS"

        //////////////////////////////////////////////////////////////////////////
        // Player control
        private void UpdateSpeed(double Rate)
        {
            switch (Rate)
            {
                case 1.0:
                    rbdlbrate1.Checked = true;
                    break;

                case 2.0:
                    rbdlbrate2.Checked = true;
                    break;

                case 3.0:
                    rbdlbrate3.Checked = true;
                    break;

                case 4.0:
                    rbdlbrate4.Checked = true;
                    break;

                case 5.0:
                    rbdlbrate5.Checked = true;
                    break;

                default:
                    
                    break;
            }
        }


        private void play()
        {
            lock (General.m_playerState.stateLock)
            {
                // Set direct playback state
                General.m_playerState.dblRate = 1;
                General.m_playerState.state = General.eState.eST_PlayFwd;
            }
        }

        private void reverse()
        {
            lock (General.m_playerState.stateLock)
            {
                // Set reverse playback state
                General.m_playerState.dblRate = 1;
                General.m_playerState.state = General.eState.eST_PlayRev;
            }
        }

        private void pause()
        {
            lock (General.m_playerState.stateLock)
            {
                // Set pause state
                General.m_playerState.dblRate = 1;
                General.m_playerState.state = General.eState.eST_Pause;
            }
        }

        private void stepFwd()
        {
            lock (General.m_playerState.stateLock)
            {
                // Set single frame forward state
                General.m_playerState.state = General.eState.eST_StepFwd;
            }
        }

        private void stepBack()
        {
            lock (General.m_playerState.stateLock)
            {
                // Set single frame backward state
                General.m_playerState.state = General.eState.eST_StepRev;
            }
        }

        private void fastFwd()
        {
            lock (General.m_playerState.stateLock)
            {
                // Set needed rate and forward playback state
                if (General.m_playerState.state == General.eState.eST_PlayFwd)
                {
                    if (General.m_playerState.dblRate < 5.0)
                    {
                        General.m_playerState.dblRate += 1.0;
                    }
                    else
                    {
                        UpdateStatus("Maximum Limit Reach 5X!", "error");
                    }
                }
                else
                {
                    General.m_playerState.dblRate = 2.0;
                    General.m_playerState.state = General.eState.eST_PlayFwd;
                }
                UpdateSpeed(General.m_playerState.dblRate);
            }
        }

        private void FastFwdRev(double Rate, string RunningState )
        {
            lock (General.m_playerState.stateLock)
            {
                if (RunningState == "FORWARD")
                {
                    General.m_playerState.dblRate = Rate;
                    General.m_playerState.state = General.eState.eST_PlayFwd;
                }
                else
                {
                    General.m_playerState.dblRate = Rate;
                    General.m_playerState.state = General.eState.eST_PlayRev;
                }
            }
        }

        private void fastBackw()
        {
            lock (General.m_playerState.stateLock)
            {
                // Set needed rate and reverse playback state
                if (General.m_playerState.state == General.eState.eST_PlayRev)
                {
                    if (General.m_playerState.dblRate < 5.0)
                    {
                        General.m_playerState.dblRate += 1.0;
                    }
                    else
                    {
                        UpdateStatus("Maximum Limit Reach 5X!", "error");
                    }
                }
                else
                {
                    General.m_playerState.dblRate = 2.0;
                    General.m_playerState.state = General.eState.eST_PlayRev;
                }
            }
            UpdateSpeed(General.m_playerState.dblRate);
        }

        private void seek(double Pos)
        {
            lock (General.m_playerState.stateLock)
            {
                // Request frame at the specified position
                General.m_playerState.dblFrameRequest = Pos;
            }

            // Start worker (e.g. if error during playback occurs)
            //m_bWork = true;
        }

        private void rewindToStart()
        {
            // Seek to zero position
            seek(0);
        }

        private void rewindToEnd()
        {
            // Seek to duration
            seek(General.m_playerState.dblDuration);
        }

        private void buttonPlay_Click(object sender, EventArgs e)
        {
            play();
            rbForword.Checked = true;
            UpdateSpeed(General.m_playerState.dblRate);
        }

        private void buttonFastForward_Click(object sender, EventArgs e)
        {
            fastFwd();
            rbForword.Checked = true;
        }

        private void buttonFrFwd_Click(object sender, EventArgs e)
        {
            stepFwd();
        }

        private void buttonPause_Click(object sender, EventArgs e)
        {
            pause();
        }

        private void buttonFastBackward_Click(object sender, EventArgs e)
        {
            fastBackw();
            rbReverse.Checked = true;
        }

        private void buttonStop_Click(object sender, EventArgs e)
        {
            General.m_playerState.dblRate = 1.0;
            rbForword.Checked = true;
            UpdateSpeed(General.m_playerState.dblRate);

            pause();
            rewindToStart();
        }

        private void buttonFrBack_Click(object sender, EventArgs e)
        {
            stepBack();
        }

        private void trackBarSeek_ValueChanged(object sender, EventArgs e)
        {
            // Seek to position
            double dblPos = ((double)trackBarSeek.Value / (double)trackBarSeek.Maximum) * General.m_playerState.dblDuration;

            if (dblPos < General.m_playerState.dblDuration)
                seek(dblPos);
        }

        private void trackBarSeek_MouseDown(object sender, MouseEventArgs e)
        {
            // Jump to the clicked location
            double dblValue = ((double)(e.X) / (double)(trackBarSeek.Width)) * (trackBarSeek.Maximum - trackBarSeek.Minimum);
            if (dblValue >= 0)
                trackBarSeek.Value = Convert.ToInt32(dblValue);
        }



        //////////////////////////////////////////////////////////////////////////
        // Update controls methods

        #endregion


        #region "PANEL WINDOW MOVABLE"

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

        private void lbInventory_MouseDown(object sender, MouseEventArgs e)
        {
            ReleaseCapture();
            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }

        #endregion


        #region "FORM CLOSING"

        private void btnClose_Click(object sender, EventArgs e)
        {
            DisposeAllResources();
            this.Close();
        }

        private void DisposeAllResources()
        {
            try
            {
                pause();
                rewindToStart();

                
                //Thread.Sleep(200);

                if (cancelSource != null)
                {
                    cancelSource.Cancel(); // Request cancellation
                }
                Thread.Sleep(200);
                if (AutomationThread != null && AutomationThread.IsAlive)
                {
                    AutomationThread.Join(); // Wait for thread to finish
                    AutomationThread = null; // Optionally set to null
                }

                Thread.Sleep(100);
               
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cleaning up: " + ex.Message);
            }
        }
        #endregion

        private void rbdlbrate1_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (rbdlbrate1.Checked == true)
                    FastFwdRev(1.0, RunningState);
               
            }
            catch { }
        }

        private void rbdlbrate2_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (rbdlbrate2.Checked == true)
                    FastFwdRev(2.0, RunningState);
            }
            catch { }
        }

        private void rbdlbrate3_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (rbdlbrate3.Checked == true)
                    FastFwdRev(3.0, RunningState);
            }
            catch { }
        }

        private void rbdlbrate4_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (rbdlbrate4.Checked == true)
                    FastFwdRev(4.0, RunningState);
            }
            catch { }
        }

        private void rbdlbrate5_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (rbdlbrate5.Checked == true)
                    FastFwdRev(5.0, RunningState);
            }
            catch { }
        }

        private void rbForword_CheckedChanged(object sender, EventArgs e)
        {
            try
            {   
                if (rbForword.Checked == true)
                {
                    RunningState = "FORWARD";
                    //General.m_playerState.dblRate = 1.0;
                    FastFwdRev(General.m_playerState.dblRate, RunningState);
                }
            }
            catch { }
        }

        private void rbReverse_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (rbReverse.Checked == true)
                {
                    RunningState = "REVERSE";
                    //General.m_playerState.dblRate = 1.0;
                    FastFwdRev(General.m_playerState.dblRate, RunningState);
                }
            }
            catch { }
        }

        private void textBoxToPos_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Return || e.KeyCode == Keys.Tab)
            {
                // Parse string to position and seek to pos
                string strTime = textBoxToPos.Text;
                double dblPos = ParseTime(ref strTime);
                if (dblPos >= 0)
                {
                    textBoxToPos.Text = strTime;
                    seek(dblPos);
                }

                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }
        public double ParseTime(ref string _strTime)
        {
            double dblMSec = 0;
            int nSec = 0, nMinutes = 0, nHours = 0;

            // Get msec and cut-off last part
            int nMsecPos = _strTime.LastIndexOf('.');
            if (nMsecPos >= 0)
            {
                Double.TryParse(_strTime.Substring(nMsecPos), out dblMSec);
                _strTime = _strTime.Substring(0, nMsecPos);
            }

            // Now parse something like HH:MM:SS or MM:SS or SS 
            string[] arrParts = _strTime.Split(':');
            if (arrParts.Length > 0)
            {
                Array.Reverse(arrParts); // SS:MM:HH or SS:MM or SS 

                Int32.TryParse(arrParts[0], out nSec);
                if (arrParts.Length > 1)
                    Int32.TryParse(arrParts[1], out nMinutes);
                if (arrParts.Length > 2)
                    Int32.TryParse(arrParts[2], out nHours);
            }

            double dblPos = nHours * 3600 + nMinutes * 60 + nSec + dblMSec;

            _strTime = (secTime2DTime(dblPos)).ToString("HH:mm:ss.fff");

            return dblPos;
        }


        private void comboBoxVideoFormat_SelectedIndexChanged(object sender, EventArgs e)
        {
            lock (m_objLock)
            {
               
                General.M_AvProps.vidProps.eVideoFormat = (eMVideoFormat)comboBoxVideoFormat.SelectedItem;
            }
        }

        private void lbInventoryState_TextChanged(object sender, EventArgs e)
        {
            if(lbInventoryState.Text.ToUpper()=="PASS")
            {
                lbInventoryState.ForeColor = Color.Green;
            }
            else
            {
                lbInventoryState.ForeColor = Color.Red;
            }
        }




        string PreviewState = "O";
        private void btnSavePreviewState_Click(object sender, EventArgs e)
        {
            try
            {
                string NewMessage = "Do You want to Change Preview Status ?" + Environment.NewLine;
                NewMessage += "            Parent ID -" + lbInventory.Text + Environment.NewLine;
                NewMessage += "            TcrIn - " + PlaylistSOM + Environment.NewLine;
                NewMessage += "            Segment No-" + PlaylistSegmentNo + Environment.NewLine;
                NewMessage += "            Seg Duration-" + PlaylistSegmentDuration + Environment.NewLine;

                if (MessageBox.Show(NewMessage, "Preview State", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
                {
                    string SaveQuery = $"UPDATE {General.DatabaseTableName} SET prevstatus='{PreviewState}' , prevdate='{DateTime.Now.ToString("yyyy-MM-dd")}',prevuser='{General.PreviewUser}',remarks=concat(ifnull(remarks,''),'  ' ,'{txtRemarks.Text}') where sno='{PlaylistSRNO}' and  parentid='{lbInventory.Text}' and tcrin='{PlaylistSOM}' and segmentno='{PlaylistSegmentNo}' and segmentduration='{PlaylistSegmentDuration}'  limit 1";
                    
                    if (General.SavePreviewState(SaveQuery))
                    {
                        MessageBox.Show("Record Update Successfully...", "Preview State", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("Record Update Fail...", "Preview State", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
            }
        }

        private void rbPass_CheckedChanged(object sender, EventArgs e)
        {
            PreviewState = "O";
        }

        private void rbFail_CheckedChanged(object sender, EventArgs e)
        {
            PreviewState = "F";
        }

        private void rbPending_CheckedChanged(object sender, EventArgs e)
        {
            PreviewState = "P";
        }
    }

   
}
