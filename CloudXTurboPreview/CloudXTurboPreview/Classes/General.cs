using MediaInfo.DotNetWrapper;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xabe.FFmpeg;
using System.Runtime.InteropServices;
using MediaInfo;
using System.Reflection;
using System.Data;
using System.Security.Cryptography;
using MySql.Data.MySqlClient;
using System.Net.NetworkInformation;
using System.Collections.ObjectModel;

using MFORMATSLib;
using System.Diagnostics;

namespace CloudXTurboPreview
{
    class General
    {

        [DllImport("MediaInfo.dll")]
        private static extern IntPtr MediaInfo_New();

        [DllImport("MediaInfo.dll")]
        private static extern void MediaInfo_Delete(IntPtr Handle);

        [DllImport("MediaInfo.dll")]
        private static extern IntPtr MediaInfo_Open(IntPtr Handle, [MarshalAs(UnmanagedType.LPWStr)] string FileName);

        [DllImport("MediaInfo.dll")]
        private static extern void MediaInfo_Close(IntPtr Handle);

        [DllImport("MediaInfo.dll")]
        private static extern IntPtr MediaInfo_Inform(IntPtr Handle, uint Reserved);

        [DllImport("MediaInfo.dll")]
        private static extern IntPtr MediaInfo_Get(
            IntPtr Handle,
            uint StreamKind,
            uint StreamNumber,
            [MarshalAs(UnmanagedType.LPWStr)] string Parameter,
            uint InfoKind,
            uint SearchKind);

        private const uint Stream_General = 0;
        private const uint Info_Text = 0;

        public static object ObjMutex = new object();
        public static object ObjMutexInterface = new object();

        public static string ChannelName { get; set; }
        public static string ChannelIP { get; set; }

        public static int ServerPort = 7003;
        public static bool PlaywithSOM { get; set; }
        public static string ClipPath { get; set; }
        public static string MainClipPath { get; set; }
        public static string BackupClipPath { get; set; }
        
        public static bool BackUpFlag { get; set; }
       
        public static string PreviewDefaultOutputFormat { get; set; }

        public static bool IsPreviewNDIOut { get; set; }
      
        public static bool IsPreviewSDIOut { get; set; }
        
        public static string NDIPreviewOutName { get; set; }
       
        public static string NDIPreviewOutScalingQuality { get; set; }

        public static string SDIPreviewOutName { get; set; }

        public static string SDIPreviewOutPort { get; set; }

        public static string ServerIP { get; set; }

        public static bool IsValidateFromMedialooks = false;

        public static bool FileValidationCheckPerFrame = false;

        public static double SegmentedPreviewCurrentFrame = 0;

        public static string ActualSom = "";

        public static string CurrentEngineType = "";

        public static string PreviewState = string.Empty;
        //For Output Format
        public static string OutputFormat = string.Empty;
        //NDI Master Output

        public static string PreviewUser = "ANCHIT";
        

        public static string FileFormats = "";
        public static string RedZoneAlertIpAddress = "";
        public static string RedZoneAlertPort = "";
        public static string PassFailFilepath = "";

        //Lock For Preview Automation
        public static object LockAutomationThread = new object();
        //Current Preview Frame
        public static double PreviewCurrentFrame = 0;
        //For PreView Speed
        public static int XFactor = -1;
        //For Preview Proerty
        public static string XPreviewProperty = string.Empty;

        public static Preview PreviewObj;

        public static Render RenderObj;

        

        public static DataTable PreviewData = null;

        public static string RedAlertZoneMessage = "";
        public static string TextValidationMessage = "";

        public static bool SubClipMode { get; set; } = true;
        public static string ChannelId { get; set; } = string.Empty;


        //Reader for file Play
        public static MFReaderClass PreviewReader;
        //NDI Master OutPut
        public static MFRendererClass NDIRendererOut;
        //SDI Master OutPut
        public static MFRendererClass SDIRendererOut;
        //Render List
        public static List<string> ListViewRenderers = new List<string>();
        //For Reader 
        public static M_AV_PROPS M_AvProps;




        public enum eState
        {
            eST_PlayFwd,
            eST_Pause,
            eST_PlayRev,
            eST_StepFwd,
            eST_StepRev
        };
        public class PlayerState
        {
            public Object stateLock = new Object();
            public eState state;
            public double dblFrameRequest;
            public double dblDuration;
            public double dblRate;
            public string strFileName;
            public bool bLoop;
        }

        public static PlayerState m_playerState;

        #region "FILE VALIDATION PROCESS"

        //for validation process state (Is it running or not)
        public static bool IsValidateProcessRunning { get; set; }

        //Reader for file Play
        private static MFReaderClass FileValidateReader = new MFReaderClass();

        //For Log
        public static string ValidateDataLog = "";



        //procedure for file validation CheckPreviewFile
        public static async void CheckPreviewFile()
        {
            try
            {
               
                ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) Call Process : Check Preview Files ";
                //Check the list is not empty or already in running mode 
                if (General.PreviewData == null )
                {
                    IsValidateProcessRunning = false;
                    ValidateLog("[ClassGeneral](CheckPreviewFile) Validation Process Stop, Due to Non-Availablity of Playlist");
                    return;
                }

                //process strat varriable declaration
                string FileMediaInfo = "";
                bool IsValidFile = false;
                
                IsValidateProcessRunning = true;

                //Copy all the row from Preview Data to DistinctPreviewList List
                var DistinctPreviewList = PreviewData.AsEnumerable().Select(row => new { ParentID = row.Field<string>("parentID"), PlayListSOM = row.Field<string>("tcrin"), PlaylistDuration = row.Field<string>("duration") }).Distinct().ToList();
                
                ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) Get the Distinct Preview List";
                //Check all the files from Local & Validate
                foreach (var NewRow in DistinctPreviewList)
                {
                    ValidateDataLog = ValidateDataLog + "\n\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) Validateing Row : " + NewRow.ParentID;
                    IsValidFile = false;
                    string FileStatus = "FILE NOT FOUN";

                    //check the files is available in the local or not 
                    string FileWithPath = Directory.EnumerateFiles(General.ClipPath).FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals(NewRow.ParentID, StringComparison.OrdinalIgnoreCase));

                    //if available then start the process
                    if (FileWithPath != null)
                    {
                        ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " File Found on Storage ";
                        //check the file validity with FFMPEG 
                        IsValidFile = await General.CheckWithFFMPEG(FileWithPath);
                        if (IsValidFile)
                        {
                            ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " file validate by FFmpeg : PASS";
                            //check the file validity with Mediainfo 
                            FileMediaInfo = General.GetGeneralParameter(FileWithPath, "error");
                            if (FileMediaInfo.ToString().Contains("errors"))
                            {
                                // MediaInfo validation failed
                                IsValidFile = false;
                                FileMediaInfo = "";
                                FileStatus = "MEDIA INFO ERROR";
                                ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " file validate by Mediainfo : " + FileStatus;
                            }
                            else
                            {
                                // FFmpeg & MediaInfo validation passed
                                IsValidFile = true;
                                FileStatus = "PASS";
                                ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " file validate by Mediainfo : " + FileStatus;
                                if (IsValidateFromMedialooks)
                                {
                                    //Check with Medialooks SDK
                                    string ActualSOM = "";
                                    string ActualDuration = "";
                                    try
                                    {
                                        //Open the file with reader
                                        FileValidateReader.ReaderOpen(FileWithPath, "audio_track=all");

                                        //Get the start timecode SOM
                                        (FileValidateReader as IMFProps).PropsGet("info::start_timecode", out ActualSOM);

                                        //Get the actual duration
                                        FileValidateReader.PropsGet("info::duration", out ActualDuration);

                                        //convert second to hour minute sec
                                        TimeSpan ts_dur = TimeSpan.FromSeconds(Convert.ToDouble(ActualDuration));

                                        //get duration in string format 
                                        ActualDuration = ts_dur.Hours.ToString("00") + ":" + ts_dur.Minutes.ToString("00") + ":" + ts_dur.Seconds.ToString("00") + ":" + (ts_dur.Milliseconds / 40).ToString("00");

                                        if ((ActualSOM == NewRow.PlayListSOM) && (Math.Abs(GetFrameFromTime(ActualDuration) - GetFrameFromTime(NewRow.PlaylistDuration)) > 24))
                                        {
                                            //Check the file validity
                                            if (!ValidateFileWithMFReader(FileWithPath, ActualSOM, GetFrameFromTime(ActualDuration), false))
                                            {
                                                IsValidFile = false;
                                                FileStatus = "OPEN FILE ERROR";
                                                ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " file validate by Medialooks : " + FileStatus;
                                            }
                                            else
                                            {
                                                // FFmpeg & MediaInfo validation passed
                                                IsValidFile = true;
                                                FileStatus = "PASS";
                                                ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " file validate by Medialooks : " + FileStatus;
                                            }
                                        }
                                        else
                                        {
                                            // FFmpeg & MediaInfo validation passed
                                            IsValidFile = true;
                                            FileStatus = "FILE MISMATCH ERROR";
                                            ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " file validate by Medialooks : " + FileStatus;
                                        }
                                    }
                                    catch (Exception)
                                    {
                                        ActualSOM = "00:00:00:00";
                                        ActualDuration = "0";
                                    }
                                }
                            }
                        }
                        else
                        {
                            // FFmpeg validation failed
                            FileStatus = "FFPROBE ERROR";
                            ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " file validate by FFmpeg : " + FileStatus;
                            
                        }
                    }


                    // Update the PreviewData table with validation result
                    if (IsValidFile)
                    {
                        PreviewData.AsEnumerable().Where(r => r.Field<string>("ParentID") == NewRow.ParentID).ToList().ForEach(r => { r.SetField("Validate", FileStatus); r.SetField("mediainfo", FileMediaInfo); });
                    }
                    else
                    {
                        PreviewData.AsEnumerable().Where(r => r.Field<string>("ParentID") == NewRow.ParentID).ToList().ForEach(r => r.SetField("Validate", FileStatus));
                    }

                    // Log validation status for the current row
                    ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) " + NewRow.ParentID + " File Validation Final Status : " + FileStatus;
                }

                // Final log after completing validation for all files
                ValidateDataLog = ValidateDataLog + "\n\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) File Validation Process Complete, Total File Processed : " + DistinctPreviewList.Count  +" |  ************************************************************************* \n\n\n\n";
                ValidateLog(ValidateDataLog);
                IsValidateProcessRunning = false;

            }
            catch (Exception Ex)
            {
                // Reset validation status in case of exception
                IsValidateProcessRunning = false;
            }
           
        }


        /// Validates a media file using MFReader by seeking to 4 positions.
        public static  bool ValidateFileWithMFReader(string FilePath, string PlaylistSom, long PlaylistDuration, bool IsNotSegment)
        {
            MFFrame NewFrame = null;
            Stopwatch TotalTimeTaken = new Stopwatch();
            
            //breake the file in equal frames (1 minute file 2 times , 2 minute file 4 times, 3 minute file 6 times)
            int TotalSeprationForFile = PlaylistDuration <= 1500 ? 2 : (int)((double)PlaylistDuration / 1500) * 2; 

            //get the frame diffrence
            long FrameDiffenece = PlaylistDuration / TotalSeprationForFile;

            //loop for check the each frame difference
            for (int iCount = 1; iCount < TotalSeprationForFile; iCount++)
            {
                //get the new frame for file 
                int NextJogFrame = (int)(FrameDiffenece * iCount);

                try
                {
                    //get the time from the stopwatch
                    TotalTimeTaken.Restart();

                    //get the frame to verify
                    FileValidateReader.SourceFrameGetByNumber(NextJogFrame, -1, out NewFrame, "");

                    //extract the exact counter current frame
                    NewFrame.MFTimeGet(out var FinalFrame);

                    //stop the counter 
                    TotalTimeTaken.Stop();

                    //check the counter excced then second to get a single frame and extra counter not match to the Next Jog Frame counter then retur false 
                    if (TotalTimeTaken.ElapsedMilliseconds > 3000 || (NewFrame != null && Math.Abs(FinalFrame.tcFrame.nExtraCounter - NextJogFrame) > 24))
                    {
                        ValidateDataLog = ValidateDataLog + "\n" + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + "[ClassGeneral](CheckPreviewFile) File Contarint Fail, Total Time Taken : " + TotalTimeTaken.ElapsedMilliseconds + " | Extra Counter Mismatch : " + FinalFrame.tcFrame.nExtraCounter + " != " + NextJogFrame;
                        //File fail
                        return false;
                    }
                    
                }
                catch (Exception ex)
                {
                    return false;
                }
                
            }
            if (NewFrame != null)
            {
                Marshal.ReleaseComObject(NewFrame);
                NewFrame = null;
            }

            return true;


        }

        #endregion "FILE VALIDATION PROCESS"



        public static void ReadPreviewConfig()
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
                        ChannelName = "PREVIEW";
                        ChannelIP = dtset.Tables["SERVER"].Rows[0]["ServerIP"].ToString();
                        ServerPort = Convert.ToInt32(dtset.Tables["SERVER"].Rows[0]["ServerPort"].ToString());
                        ClipPath = MainClipPath = dtset.Tables["SERVER"].Rows[0]["PrimaryContentLocation"].ToString();
                        BackupClipPath = dtset.Tables["SERVER"].Rows[0]["SecondaryContentLocation"].ToString();
                        BackUpFlag = Convert.ToBoolean(dtset.Tables["SERVER"].Rows[0]["SwitchToBackUp"].ToString());
                        PlaywithSOM = Convert.ToBoolean(dtset.Tables["SERVER"].Rows[0]["CheckWithSOM"].ToString());
                        

                        PreviewDefaultOutputFormat = dtset.Tables["PREVIEW"].Rows[0]["PreviewDefaultOutputFormat"].ToString();
                        IsPreviewNDIOut = Convert.ToBoolean(dtset.Tables["PREVIEW"].Rows[0]["PreviewNDIOut"].ToString());
                        NDIPreviewOutName = dtset.Tables["PREVIEW"].Rows[0]["PreviewNDIOutName"].ToString();
                        IsPreviewSDIOut = Convert.ToBoolean(dtset.Tables["PREVIEW"].Rows[0]["PreviewSDIOut"].ToString());
                        SDIPreviewOutPort = dtset.Tables["PREVIEW"].Rows[0]["PreviewSDIOutPort"].ToString();


                        IsValidateFromMedialooks = Convert.ToBoolean(dtset.Tables["VALIDATION"].Rows[0]["FileValidationCheckMode"].ToString());
                        FileValidationCheckPerFrame = Convert.ToBoolean(dtset.Tables["VALIDATION"].Rows[0]["FileValidationCheckPerFrame"].ToString());
                        PassFailFilepath = dtset.Tables["VALIDATION"].Rows[0]["TextFilePath"].ToString();
                        FileFormats = dtset.Tables["VALIDATION"].Rows[0]["FileFormats"].ToString();
                        RedZoneAlertIpAddress = dtset.Tables["VALIDATION"].Rows[0]["RedZoneAlertIpAddress"].ToString();
                        RedZoneAlertPort = dtset.Tables["VALIDATION"].Rows[0]["RedZoneAlertPort"].ToString();

                        DatabaseName = dtset.Tables["DATABASE"].Rows[0]["DatabaseName"].ToString().Trim();
                        DatabaseTableName = dtset.Tables["DATABASE"].Rows[0]["DatabaseTableName"].ToString().Trim();
                        DatabaseCommandTimeout = Convert.ToInt16(dtset.Tables["DATABASE"].Rows[0]["DatabaseCommandTimeout"]);
                        DatabaseCNFKey = dtset.Tables["DATABASE"].Rows[0]["DatabaseCNFKey"].ToString().Trim();

                        AssignCredentials();

                        ConnectionString = "Database=" + DatabaseName + "; username=" + DatabaseUserName + "; password=" + DatabasePassword + ";" +
                         "Pooling=false; default command timeout=" + DatabaseCommandTimeout + "; Server=" + DatabaseIP + "; port=" + DatabaseMySqlPort.ToString() + "; Connect Timeout= " + DatabaseCommandTimeout + ";";
                        IsConnected = TestConnection();



                        //Intialize the Object
                        PreviewReader = new MFReaderClass();
                        //Get All Output Render List
                        FillRenderers();
                        //Set Scale
                        InitVideoScaleFormats();

                        #region MasterOut Init

                        //NDI OUT
                        if (General.IsPreviewNDIOut)
                        {
                            try
                            {
                                if (NDIRendererOut == null)
                                {
                                    NDIRendererOut = new MFRendererClass();
                                }
                                NDIRendererOut.DeviceSet(eMFDeviceType.eMFDT_Video, ListViewRenderers.FindIndex(X => X.Contains("NDI")), "");
                                NDIRendererOut.PropsSet("line-out", General.ChannelName);
                                General.Log("[ClassRenderer](Constructor) Start NDI Line with Name : " + General.ChannelName);
                            }
                            catch (Exception Ex)
                            {
                                General.IsPreviewNDIOut = false;
                                General.Log(" [ClassRenderer](Constructor) Error in Start NDI Line, Error Detail : " + Ex.Message.ToString());
                            }
                        }
                        //SDI OUT
                        if (General.IsPreviewSDIOut)
                        {
                            try
                            {
                                if (SDIRendererOut == null)
                                {
                                    SDIRendererOut = new MFRendererClass();
                                }

                                SDIRendererOut.DeviceSet(eMFDeviceType.eMFDT_Video, ListViewRenderers.FindIndex(X => X.Contains(General.SDIPreviewOutPort)), "");
                                General.Log(" [ClassRenderer](Constructor) Start SDI with Port : " + General.SDIPreviewOutPort);
                            }
                            catch (Exception Ex)
                            {
                                General.IsPreviewSDIOut = false;
                                General.Log(" [ClassRenderer](Constructor) Error in Start SDI Port " + General.SDIPreviewOutPort + ", Error Detail : " + Ex.Message.ToString());
                            }
                        }

                        m_playerState = new PlayerState();

                        #endregion
                    }
                }
            }
            catch (Exception ex)
            {
                //Log(" [ClassProgram](ReadConfig) , Error is: " + ex.ToString());
            }
        }

        public static void ReadChannelData()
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

                ChannelId = string.Join(",", channelIds);

                
            }
            catch (Exception ex)
            {
                //MessageBox.Show("Error loading channel config: " + ex.Message);
            }
        }
        public static void InitVideoScaleFormats()
        {


            M_AvProps = new M_AV_PROPS();
            M_AvProps.vidProps.eVideoFormat = (eMVideoFormat)Enum.Parse(typeof(eMVideoFormat), General.PreviewDefaultOutputFormat);
        }

        private static void FillRenderers()
        {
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
            catch (Exception e)
            {

            }
        }



        private static readonly string[] VideoExtensions =
        {
            ".mp4", ".mxf", ".avi", ".mov", ".flv", ".wmv", ".webm", ".mpeg", ".mpg", ".3gp"
        };

        public static IEnumerable<string> GetAllVideoFiles(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
            {
                Console.WriteLine($"Directory does not exist: {directoryPath}");
                return Enumerable.Empty<string>();
            }

            var files = Directory.EnumerateFiles(directoryPath, "*.*", SearchOption.AllDirectories)
                .Where(f => VideoExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase));

            return files;
        }

        public static async Task<bool> CheckWithFFMPEG(string FilePath)
        {
            try
            {
                if(!File.Exists(FilePath))
                {
                    Console.WriteLine("File does not exist.");
                    return false;
                }

                try
                {
                    //// Initialize FFmpeg executables (downloads if missing)



                    FFmpeg.SetExecutablesPath(@"E:\CloudX\CloudX Preview\CloudXTurboPreview\CloudXTurboPreview\bin\x64\Debug\FFmpeg\bin");

                    // Get media info
                    IMediaInfo mediaInfo = await FFmpeg.GetMediaInfo(FilePath);

                    // Must have at least one video stream
                    var videoStream = mediaInfo.VideoStreams.FirstOrDefault();
                    if (videoStream == null)
                    {
                        Console.WriteLine("No video stream found.");
                        return false;
                    }

                    // Check basic properties
                    if (mediaInfo.Duration.TotalSeconds <= 0)
                    {
                        Console.WriteLine("Invalid duration.");
                        return false;
                    }

                    if (videoStream.Width <= 0 || videoStream.Height <= 0)
                    {
                        Console.WriteLine("Invalid resolution.");
                        return false;
                    }

                    if (videoStream.Framerate <= 0)
                    {
                        Console.WriteLine("Invalid framerate.");
                        return false;
                    }

                    if (videoStream.Bitrate <= 0)
                    {
                        Console.WriteLine("Invalid bitrate.");
                        return false;
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error validating video: {ex.Message}");
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string GetGeneralParameter(string filePath, string parameter)
        {

            IntPtr handle = MediaInfo_New();
            if (handle == IntPtr.Zero)
                throw new Exception("Failed to create MediaInfo handle");

            MediaInfo_Open(handle, filePath);

            IntPtr ptr = MediaInfo_Inform(handle, 0);
            string info = Marshal.PtrToStringUni(ptr);

            MediaInfo_Close(handle);
            MediaInfo_Delete(handle);

            return info;

        }



        #region "Database Veriables"
       
        static string DatabaseIP = string.Empty;
        static int DatabaseMySqlPort;
        static string DatabaseUserName = string.Empty;
        static string DatabasePassword = string.Empty;

        public static string DatabaseName = string.Empty;
        public static string DatabaseTableName = string.Empty;
        public static string DatabaseCNFKey = "";
        public static int DatabaseCommandTimeout;
        static string ConnectionString = string.Empty;
       
        static MySqlConnection ObjMySqlCon;
        public static bool IsConnected = false;
        #endregion

        #region "Database"

        private static bool PingHost(string nameOrAddress)
        {
            bool pingable = false;
            Ping pinger = new Ping();
            try
            {
                PingReply reply = pinger.Send(nameOrAddress);
                pingable = reply.Status == IPStatus.Success;
            }
            catch (PingException)
            {
                // Discard PingExceptions and return false;
            }
            return pingable;
        }

        private static  bool CreateConnection()
        {
            string LogDetails = string.Empty;
            string LogStart = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t";
            try
            {
                LogDetails = "[Configuration](CreateConnection) Create Connection With Database";
                if (PingHost(DatabaseIP) == false)
                {
                    LogDetails = LogDetails + Environment.NewLine + LogStart + "[Configuration](CreateConnection) Database Server System [ " + DatabaseIP + " ] Down in Network !";
                    Log(LogDetails);
                    return false;
                }
                
                    ObjMySqlCon = new MySqlConnection(ConnectionString);
                    if (ObjMySqlCon.State == ConnectionState.Closed)
                    {
                        ObjMySqlCon.Open();
                        return true;
                    }
                    else if (ObjMySqlCon.State == ConnectionState.Open || ObjMySqlCon.State == ConnectionState.Broken)
                    {
                        ObjMySqlCon.Close();
                        ObjMySqlCon.Open();
                        return true;
                    }
                
               
                
                return false;
            }
            catch (Exception Ex)
            {
                LogDetails = LogDetails + Environment.NewLine + LogStart + "[Configuration](CreateConnection) Error in Open Connection  : " + Ex.Message;
                Log(LogDetails);
                return false;
            }
        }

        private static void CloseConnection()
        {
            string LogDetails = string.Empty;
            string LogStart = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t";
            try
            {
                LogDetails = "[Configuration](CloseConnection) Close Connection With Database";
                
                    if (ObjMySqlCon.State != ConnectionState.Closed)
                    {
                        ObjMySqlCon.Close();
                        LogDetails = LogDetails + Environment.NewLine + LogStart + "[Configuration](CloseConnection) MySQL Database Connection Close Successfully";
                    }
               
            }
            catch (Exception Ex)
            {
                LogDetails = LogDetails + "\n" + LogStart + "[Configuration](CloseConnection) Error in Operation : " + Ex.Message;
                Log(LogDetails);
            }

        }

        public static bool TestConnection()
        {
            try
            {
                if (CreateConnection())
                {
                    CloseConnection();
                    return true;
                }
                CloseConnection();
                return false;
            }
            catch (Exception ex)
            {
                Log(" [Configuration TestConnection()] Error In Testing Connection !" + ex.ToString());
                return false;
            }
        }
        public static DataTable GEtDbData(string query)
        {
            DataTable dt = new DataTable();

            try
            {
                // Always create a NEW connection instead of using a static one
                using (MySqlConnection conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    using (MySqlDataAdapter sda = new MySqlDataAdapter(cmd))
                    {
                        sda.Fill(dt);
                    }
                }

                return dt; // always return DataTable (empty if no rows)
            }
            catch (Exception ex)
            {
                Log($"[GetDbData] Error: {ex}");
                return null; // Or return dt to avoid null-checks everywhere
            }
        }
        public static bool SavePreviewState(String Query)
        {
            
            try
            {
                if (CreateConnection())
                {
                    MySqlCommand cmd = new MySqlCommand(Query, ObjMySqlCon);
                    
                    int result = cmd.ExecuteNonQuery();
                    if (result > 0)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }

                }
                return false; ;
            }
            catch (Exception ex)
            {
                Log(ex.ToString());
                return false; ;
            }
            finally
            {
                CloseConnection();
            }

        }

        #endregion





        #region "DATABASE CNF"

        private const int UNUSED_BUFFER_LENGTH = 4;
        private const int LOGIN_KEY_LENGTH = 20;
        private const int CIPHER_STORE_LENGTH = 4;


        public static string ReadDBFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    Log(" [ClassDataBase](ReadDBFile) mylogin.cnf file not available");
                    return null;
                }
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                {
                    byte[] bufferC = new byte[UNUSED_BUFFER_LENGTH];
                    fs.Read(bufferC, 0, UNUSED_BUFFER_LENGTH);

                    if (bufferC.Length == 0 || bufferC.Length != UNUSED_BUFFER_LENGTH)
                    {
                        return null;
                    }

                    byte[] keyC = new byte[LOGIN_KEY_LENGTH];
                    fs.Read(keyC, 0, LOGIN_KEY_LENGTH);

                    //return CreateKey(key);
                    byte[] rKey = new byte[16];
                    for (int i = 0; i < keyC.Length; i++)
                    {
                        rKey[i % 16] ^= keyC[i];
                    }

                    byte[] key = rKey;
                    AesCryptoServiceProvider aes = new AesCryptoServiceProvider
                    {
                        Key = key,
                        Mode = CipherMode.ECB,
                        Padding = PaddingMode.None
                    };
                    AesCryptoServiceProvider cipher = aes;
                    ICryptoTransform decryptor = cipher.CreateDecryptor();
                    byte[] encryptedContent;
                    using (MemoryStream ms = new MemoryStream())
                    {
                        byte[] buffer = new byte[CIPHER_STORE_LENGTH];

                        while (true)
                        {
                            int bytesRead = fs.Read(buffer, 0, CIPHER_STORE_LENGTH);
                            if (bytesRead < CIPHER_STORE_LENGTH)
                            {
                                break;
                            }
                            int lineLength = BitConverter.ToInt32(buffer, 0);
                            byte[] line = new byte[lineLength];
                            fs.Read(line, 0, lineLength);
                            byte[] lineC = RemovePad(decryptor.TransformFinalBlock(line, 0, line.Length));
                            ms.Write(lineC, 0, lineC.Length);
                        }
                        encryptedContent = ms.ToArray();
                    }
                    return Encoding.UTF8.GetString(encryptedContent);
                }
            }
            catch (Exception ex)
            {
                Log(" [ClassDataBase](ReadDBFile) , Error is: " + ex.ToString());
                return null;
            }
        }

        public static byte[] RemovePad(byte[] line_Cipher)
        {
            try
            {
                int padLength = line_Cipher[line_Cipher.Length - 1];
                if (padLength > line_Cipher.Length)
                {
                    return null;
                }
                byte[] result = new byte[line_Cipher.Length - padLength];
                Array.Copy(line_Cipher, result, result.Length);
                return result;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void AssignCredentials()
        {
            try
            {
                string file_path = (System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + @"\mylogin.cnf").ToUpper().ToString();
                string DataBaseCredentials = ReadDBFile(file_path).Replace(']', ' ');
                string[] Data = DataBaseCredentials.Split('[');

                foreach (var item in Data)
                {
                    if (!string.IsNullOrEmpty(item))
                    {
                        string[] s = item.Split('\n');
                        if (s[0].ToUpper().Trim() == DatabaseCNFKey.ToUpper().Trim())
                        {
                            Log(" [ClassDataBase](AssignCredentials) , Credentials Found for MediaX");
                            foreach (var i in item.Split('\n'))
                            {
                                if (i.Contains("password"))
                                {
                                    string r = i.Replace("password = ", "");
                                    r = r.Replace("\"", "");
                                    DatabasePassword = r;
                                    Log(" [ClassDataBase](AssignCredentials) , Database Password Set");
                                }
                                else if (i.Contains("user"))
                                {
                                    string r = i.Replace("user = ", "");
                                    r = r.Replace("\"", "");
                                    DatabaseUserName = r;
                                    Log(" [ClassDataBase](AssignCredentials) , Username : " + DatabaseUserName);
                                }
                                else if (i.Contains("host"))
                                {
                                    string r = i.Replace("host = ", "");
                                    r = r.Replace("\"", "");
                                    DatabaseIP = r;
                                    Log(" [ClassDataBase](AssignCredentials) , Database IP : " + DatabaseIP);
                                }
                                else if (i.Contains("port"))
                                {
                                    string r = i.Replace("port = ", "");
                                    r = r.Replace("\"", "");
                                    DatabaseMySqlPort = Convert.ToInt32(r);
                                    Log(" [ClassDataBase](AssignCredentials) , Port : " + DatabaseMySqlPort.ToString());
                                }
                            }
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log(" [ClassDataBase](AssignCredentials) , Error is: " + ex.ToString());
            }
        }

        #endregion



        public static string GetTimeFromFrame(long frames)
        {
            const int framesPerSecond = 25;
            const int secondsPerMinute = 60;
            const int minutesPerHour = 60;
            const int framesPerMinute = framesPerSecond * secondsPerMinute;
            const int framesPerHour = framesPerMinute * minutesPerHour;

            long hours = (frames / framesPerHour) % 24;
            long remaining = frames % framesPerHour;

            long minutes = remaining / framesPerMinute;
            remaining %= framesPerMinute;

            long seconds = remaining / framesPerSecond;
            long frameRemainder = remaining % framesPerSecond;

            return $"{hours:D2}:{minutes:D2}:{seconds:D2}:{frameRemainder:D2}";
        }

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


        public static void Log(string Comment)
        {

            try
            {
                //GeneralConfiguration.Objmutex.WaitOne();
                lock (General.ObjMutex)
                {
                    // Specify a name folder.
                    string FolderPath = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "\\Debug Logs";
                    // If folder not avaliable create folder.
                    if (!Directory.Exists(FolderPath))
                    {
                        Directory.CreateDirectory(FolderPath);
                    }

                    // Add a name for the channelfolder to folderpath.
                    string ChannelPath = FolderPath + "\\" + ChannelName;
                    // If folder not avaliable create folder.
                    if (!Directory.Exists(ChannelPath))
                    {
                        Directory.CreateDirectory(ChannelPath);
                    }

                    // Create a file name for the file you want to create. 
                    string FilePath = @"" + FolderPath + "\\" + ChannelName + ".log";
                    if (!File.Exists(FilePath))
                    {
                        File.WriteAllText(FilePath, "######################################## CloudX Preview Engine Log File Created At " + DateTime.Now.ToString("dd-MMMM-yyyy HH:mm:ss") + " ########################################" + Environment.NewLine);
                    }
                    else
                    {
                        long FileLenght = new FileInfo(FilePath).Length / 1024;
                        if (FileLenght > (2048))
                        {
                            //Delete old logs which is older then 3 months 
                            string[] DebugFolders = System.IO.Directory.GetDirectories(FolderPath, "*", System.IO.SearchOption.AllDirectories);
                            foreach (string DebugFolderName in DebugFolders)
                            {
                                string[] DebugFiles = Directory.GetFiles(DebugFolderName);
                                foreach (string DebugFileName in DebugFiles)
                                {
                                    FileInfo DebugFileInfo = new FileInfo(DebugFileName);
                                    if (DebugFileInfo.CreationTime < DateTime.Now.AddMonths(-3))
                                        DebugFileInfo.Delete();
                                }
                            }
                            System.IO.File.Move(FilePath, ChannelPath + "\\" + ChannelName + DateTime.Now.ToString(" dd-MMMM-yyyy HH-mm-ss") + ".log");
                            File.WriteAllText(FilePath, "######################################## CloudX Preview Engine Log File Created At " + DateTime.Now.ToString("dd-MMMM-yyyy HH:mm:ss") + " ########################################" + Environment.NewLine);
                        }
                    }
                    System.IO.File.AppendAllText(FilePath, Environment.NewLine + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t" + ChannelName + " " + Comment);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(ChannelName + "   " + e.ToString());
            }
        }



        public static void ValidateLog(string Comment)
        {

            try
            {
                //GeneralConfiguration.Objmutex.WaitOne();
                lock (General.ObjMutex)
                {
                    // Specify a name folder.
                    string FolderPath = System.IO.Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "\\Validate Logs";
                    // If folder not avaliable create folder.
                    if (!Directory.Exists(FolderPath))
                    {
                        Directory.CreateDirectory(FolderPath);
                    }

                    // Add a name for the channelfolder to folderpath.
                    string ChannelPath = FolderPath + "\\" + ChannelName;
                    // If folder not avaliable create folder.
                    if (!Directory.Exists(ChannelPath))
                    {
                        Directory.CreateDirectory(ChannelPath);
                    }

                    // Create a file name for the file you want to create. 
                    string FilePath = @"" + FolderPath + "\\Validate.log";
                    if (!File.Exists(FilePath))
                    {
                        File.WriteAllText(FilePath, "######################################## CloudX Preview Engine Validate Log File Created At " + DateTime.Now.ToString("dd-MMMM-yyyy HH:mm:ss") + " ########################################" + Environment.NewLine);
                    }
                    else
                    {
                        long FileLenght = new FileInfo(FilePath).Length / 1024;
                        if (FileLenght > (2048))
                        {
                            //Delete old logs which is older then 3 months 
                            string[] DebugFolders = System.IO.Directory.GetDirectories(FolderPath, "*", System.IO.SearchOption.AllDirectories);
                            foreach (string DebugFolderName in DebugFolders)
                            {
                                string[] DebugFiles = Directory.GetFiles(DebugFolderName);
                                foreach (string DebugFileName in DebugFiles)
                                {
                                    FileInfo DebugFileInfo = new FileInfo(DebugFileName);
                                    if (DebugFileInfo.CreationTime < DateTime.Now.AddMonths(-3))
                                        DebugFileInfo.Delete();
                                }
                            }
                            System.IO.File.Move(FilePath, ChannelPath + "\\Validate-" + DateTime.Now.ToString(" dd-MMMM-yyyy HH-mm-ss") + ".log");
                            File.WriteAllText(FilePath, "######################################## CloudX Preview Engine Validate Log File Created At " + DateTime.Now.ToString("dd-MMMM-yyyy HH:mm:ss") + " ########################################" + Environment.NewLine);
                        }
                    }
                    System.IO.File.AppendAllText(FilePath, Environment.NewLine  + Comment);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(ChannelName + "   " + e.ToString());
            }
        }

    }


    public class RowDetailData
    {
        public String Sno { get; set; }
        public String tapeid { get; set; }
        public String parentid { get; set; }
        public String tcrin { get; set; }
        public String tcrout { get; set; }
        public String duration { get; set; }
        public String eventname { get; set; }
        public String SegmentDuration { get; set; }
        public String prevstatus { get; set; }
        public String prevdate { get; set; }
        public String lastupdate { get; set; }
        public String remarks { get; set; }
        public String archiveflag { get; set; }
        public String segmentno { get; set; }
        public String user { get; set; }
        public String title { get; set; }
        public String playlistdate { get; set; }
        public String onairtime { get; set; }
        public string Slno { get; set; }
        public String actualtimess { get; set; }

        public static void ConvertData(DataTable Dt_table, ref ObservableCollection<RowDetailData> ItemDetailList)
        {
            ItemDetailList.Clear();
            string Tcrout = "";
            string PlaylistDate = "";
            string PreviewDate = "";

            foreach (DataRow row in Dt_table.Rows)
            {
                Tcrout = "";
                PlaylistDate = "";
                PreviewDate = "";
                try
                {
                    Tcrout = GetTimeFromFrame(GetFrameFromTime(row["tcrin"] + "") + GetFrameFromTime(row["SegmentDuration"] + ""));
                }
                catch
                {
                    Tcrout = "";
                }

                var obj = new RowDetailData()
                {
                    Sno = row["sno"] + "",
                    tapeid = row["tapeid"] + "",
                    parentid = row["parentid"] + "",
                    tcrin = row["tcrin"] + "",
                    tcrout = Tcrout,
                    eventname = row["eventname"] + "",
                    duration = row["duration"] + "",
                    SegmentDuration = row["SegmentDuration"] + "",
                    prevstatus = row["prevstatus"] + "",
                    prevdate = row["prevdate"] + "",
                    lastupdate = row["lastupdate"] + "",
                    remarks = row["remarks"] + "",
                    archiveflag = row["archiveflag"] + "",
                    segmentno = row["segmentno"] + "",
                    user = row["user"] + "",
                    title = row["title"] + "",
                    playlistdate = row["playlistdate"] + "",
                    onairtime = row["onairtime"] + "",
                    Slno = row["slno"] + "",
                };
                ItemDetailList.Add(obj);
            }
        }

        public static string GetTimeFromFrame(long frames)
        {
            const int framesPerSecond = 25;
            const int secondsPerMinute = 60;
            const int minutesPerHour = 60;
            const int framesPerMinute = framesPerSecond * secondsPerMinute;
            const int framesPerHour = framesPerMinute * minutesPerHour;

            long hours = (frames / framesPerHour) % 24;
            long remaining = frames % framesPerHour;

            long minutes = remaining / framesPerMinute;
            remaining %= framesPerMinute;

            long seconds = remaining / framesPerSecond;
            long frameRemainder = remaining % framesPerSecond;

            return $"{hours:D2}:{minutes:D2}:{seconds:D2}:{frameRemainder:D2}";
        }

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

    }
    public class Channels
    {
        public string UID { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Abbreviation { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        public override string ToString()
        {
            return Abbreviation; // This is what will be shown in the CheckedListBox
        }


    }

}
