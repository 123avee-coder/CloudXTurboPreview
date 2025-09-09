using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
using System.Net.Sockets;
using System.Net;
using System.Net.NetworkInformation;

namespace CloudXTurboPreview
{
    class Program
    {
        static int AppCounter = 0;
        static Socket SocketServer;
        static Dictionary<string, Socket> InterfaceList = new Dictionary<string, Socket>();
        static ManualResetEvent AllDone = new ManualResetEvent(false);
        static List<string> InterfaceRemoveList = new List<string>();
        
        public static void Main()
        {
            //Intializing Lic file
            MFormatsSDKLic.IntializeProtection();

            //Read Channel Config
            General.ReadPreviewConfig();
            General.ReadChannelData();

            _handler += new EventHandler(Handler);
            SetConsoleCtrlHandler(_handler, true);
            // Establish an event handler to process key press events.

            Console.CancelKeyPress += new ConsoleCancelEventHandler(CrltKeyHandler);
            string LogDetails = string.Empty;
            Console.Title = "CloudX Preview Engine";
            General.PreviewObj = new Preview();
            string LogStart = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t";
            //Task.Run(() => SystemTimeThread());
            //Task.Run(() => StartServer(GeneralConfiguration.ServerPort));
            General.Log("[ClassPrograms](Constructor) Communication with TCP(CLOUD) Protocol");
            Set_App_Sequrity();
            //Log(GeneralConfiguration.ChannelName + " [ClassPrograms](Constructor) Packet Receive Thread Start", GeneralConfiguration.ChannelName);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            PreviewMenuInputResults();
            Control.CheckForIllegalCrossThreadCalls = false;
        }


        private static void PreviewMenuInputResults()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("CloudX Preview Engine Version : " + Assembly.GetExecutingAssembly().GetName().Version);
                Console.Write("\nPreview >");
                string Response = Console.ReadLine();
                if (!string.IsNullOrEmpty(Response))
                {
                    General.Log("[ClassPrograms](Constructor) Command Receive : " + Response + "");
                    switch (Response.ToUpper())
                    {
                        case "END":

                            Environment.Exit(Environment.ExitCode);
                            break;
                        case "CONFIG":
                            Application.Run(new Config());
                            break;
                        case "UI":
                            Application.Run(new PreviewParent());
                            break;
                        case "LOG":
                            Process.Start(Application.StartupPath + @"\Debug Logs\PREVIEW.log");
                            break;
                    }
                }
            }
        }



        #region TCP-SERVER-INTERFACE
        //Server
        public static void StartServer(int port)
        {
            IPAddress IpAddress = IPAddress.Any;
            IPEndPoint LocalEndPoint = new IPEndPoint(IpAddress, port);
            SocketServer = new Socket(IpAddress.AddressFamily, SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
            try
            {
                SocketServer.Bind(LocalEndPoint);
                SocketServer.Listen(100);
                SocketServer.BeginAccept(new AsyncCallback(AcceptCallback), SocketServer);

                while (true)
                {
                    AllDone.Reset();
                    if (ShowActiveTcpConnections(LocalEndPoint) != true)
                    {
                        SocketServer.BeginAccept(new AsyncCallback(AcceptCallback), SocketServer);
                    }
                    AllDone.WaitOne();
                }
            }
            catch (Exception Ex)
            {
                Console.WriteLine("Error during StartServer : " + Ex.Message.ToString());
                General.Log(General.ChannelName + " [ClassPrograms](StartServer) Error in Start Server, Error Details : " + Ex.Message.ToString());
            }
        }

        public static bool ShowActiveTcpConnections(IPEndPoint ep)
        {
            try
            {
                var connections = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections();
                foreach (TcpConnectionInformation c in connections)
                    if (c.RemoteEndPoint == ep)
                        if (c.State == TcpState.Established)
                            return true;
            }
            catch (Exception)
            { }
            return false;
        }

        public static void AcceptCallback(IAsyncResult ar)
        {
            try
            {
                AllDone.Set();

                Socket listener = (Socket)ar.AsyncState;
                Socket handler = listener.EndAccept(ar);
                StateObject state = new StateObject();
                state.workSocket = handler;
                var ip = ((IPEndPoint)handler.RemoteEndPoint).Address.ToString();
                try
                {
                    if (InterfaceList.ContainsKey(ip))
                    {
                        InterfaceList.Remove(ip);
                    }
                    InterfaceList.Add(ip, handler);
                }
                catch
                { }
                handler.BeginReceive(state.buffer, 0, StateObject.BufferSize, 0, new AsyncCallback(ServerReceiver), state);
            }
            catch (Exception Ex)
            {
                Console.WriteLine("Error during AcceptCallback : " + Ex.Message.ToString());
                General.Log("[ClassPrograms](AcceptCallback) Error in Accept Callback, Error Details : " + Ex.Message.ToString());
            }
        }

        public static void ServerReceiver(IAsyncResult ar)
        {
            string Content = string.Empty;
            StateObject state = (StateObject)ar.AsyncState;
            Socket Handler = state.workSocket;
            string clientType = string.Empty;
            try
            {
                int bytesRead = Handler.EndReceive(ar);
                if (bytesRead > 0)
                {
                    try
                    {
                        state.sb.Append(Encoding.UTF8.GetString(state.buffer, 0, bytesRead));
                        Content = state.sb.ToString();
                        if (Content.IndexOf("<EOF-WEB>") > -1)
                        {
                            state.sb.Clear();
                            clientType = "<EOF-WEB>";
                        }
                        else if (Content.IndexOf("<EOF-WIN>") > -1)
                        {
                            state.sb.Clear();
                            clientType = "<EOF-WIN>";
                            var ip = ((IPEndPoint)Handler.RemoteEndPoint).Address.ToString();
                            if (!InterfaceList.ContainsKey(ip))
                            {
                                InterfaceList.Add(ip, Handler);
                            }
                        }
                        if (clientType != string.Empty)
                        {
                            Content = Content.TrimEnd('\0');
                            OnReciveHandler(Content, Handler, (clientType == "<EOF-WEB>" ? true : false));
                        }
                    }
                    catch { }
                }
                if (Handler.Connected)
                {
                    Thread.Sleep(10);
                    Handler.BeginReceive(state.buffer, 0, StateObject.BufferSize, 0, new AsyncCallback(ServerReceiver), state);
                }
            }
            catch
            { }
        }

        public static void SendCommand(Socket handler, string packet, bool isClose, bool isResponseToAll = false)
        {
            try
            {
                //convert data to bytes
                string handlerId = string.Empty;
                byte[] SendBytes = Encoding.UTF8.GetBytes(packet);
                if (handler != null)
                {
                    try
                    {
                        if (handler.Connected)
                        {
                            handler.Send(SendBytes, 0, Encoding.UTF8.GetByteCount(packet), SocketFlags.None);

                            handlerId = ((IPEndPoint)handler.RemoteEndPoint).Address.ToString();
                            if (isClose)
                            {

                                if (InterfaceList.ContainsKey(handlerId))
                                {
                                    InterfaceList.Remove(handlerId);
                                }
                                if (packet == "\nCPLISTSTOP\n" || packet.Length > 500)
                                {
                                    Thread.Sleep(50);
                                }

                                //handler.Shutdown(SocketShutdown.Both);
                                handler.Close();
                                //handler.Dispose();

                            }
                        }
                    }
                    catch
                    {
                        // Console.WriteLine(handlerId +  "      Error during TCP Send Handler Block: " + Ex.Message.ToString());
                    }
                }


                if (isResponseToAll)
                {
                    lock (General.ObjMutexInterface)
                    {
                        try
                        {
                            foreach (var client in InterfaceList)
                            {
                                try
                                {
                                    Socket ActivClient = client.Value;
                                    if (client.Key != handlerId)
                                    {
                                        if (ActivClient.Connected)
                                        {
                                            ActivClient.Send(SendBytes, 0, Encoding.UTF8.GetByteCount(packet), SocketFlags.None);
                                        }
                                        else
                                        {
                                            InterfaceRemoveList.Add(client.Key);
                                        }
                                    }
                                }
                                catch (Exception Ex)
                                {
                                    InterfaceRemoveList.Add(client.Key);
                                    Console.WriteLine(client.Key + "        Error during TCP Send : " + Ex.Message.ToString());

                                }
                            }
                            foreach (var item in InterfaceRemoveList)
                            {
                                InterfaceList.Remove(item);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch (Exception Ec)
            {
                Console.WriteLine("Error during TCP Send Outer: " + Ec.Message.ToString());
            }
        }

        public static void OnReciveHandler(string ReceiveData, Socket Handler, bool isClose)
        {
            try
            {
                string Operation = string.Empty;
                string ReceiveChannelName = string.Empty;
                string Parameter = string.Empty;
                string PacketDataToSend = string.Empty;
                if (!(ReceiveData.Contains("CHECK-STATUS") || ReceiveData.Contains("PREVIEW-STATUS")))
                {
                    General.Log("[ClassPrograms](TCP Packet) Packets Receive From " + (ReceiveData.Contains("EOF-WIN") ? "Win-Client" : "Web-Client") + ": " + ReceiveData.ToString());
                    Console.WriteLine("\nPacket Recieved :" + ReceiveData);
                }

                Operation = ReceiveData.Split(new string[] { "^_^" }, StringSplitOptions.None)[1].ToString().ToUpper();
                Parameter = ReceiveData.Split(new string[] { "^_^" }, StringSplitOptions.None)[2].ToString();

                PacketDataToSend = string.Empty;

                if (Operation == "CHECK-STATUS")
                {
                    string ChannelCurrentState = "";
                   // string PreviewState = General.PreviewObj.Interface_GetPreviewData();
                    ChannelCurrentState = "\"preview\":\"" + General.PreviewState + "\"";
                    SendCommand(Handler, ChannelCurrentState, isClose);
                    return;
                }
                else if (Operation == "PREVIEW-STATUS")
                {
                    //string PreviewState = ChannelObj.Interface_GetPreviewData();
                    //PacketDataToSend = GeneralConfiguration.ChannelName + "^_^PREVIEW-STATUS^_^" + PreviewState;
                }
                else if (Operation == "PREVIEW-CUE")
                {
                    //PacketDataToSend = ChannelObj.PreviewPlay(Parameter + "~" + Operation);
                }
                else if (Operation == "STOP-FILE-CHECK")
                {
                    //if (ChannelObj.ObjClassRender.SecPreviewState)
                    //{
                    //    GeneralConfiguration.TextValidation("File Not Completed Forcefully Close By User", "CLOSED", "FRAME-OPERATION", Path.GetFileName(ChannelObj.ObjClassRender.SecFilePath), ChannelObj.ObjClassRender.SecIDDetail);
                    //}
                    //ChannelObj.ObjClassRender.SecPreviewState = false;
                }

                else if (Operation == "PREVIEW-PLAY")
                {
                    //PacketDataToSend = ChannelObj.PlayContent(Parameter + "~" + Operation);
                }
                else if (Operation == "PREVIEW-STOP")
                {
                    //PacketDataToSend = ChannelObj.PreviewStop();
                }
                else if (Operation == "PREVIEW-CONTINUE" || Operation == "PREVIEW-PAUSE" || Operation == "PREVIEW-NORMAL"
                       || Operation == "PREVIEW-JOGF" || Operation == "PREVIEW-JOGB" || Operation == "PREVIEW-SEEK"
                       || Operation == "PREVIEW-SEEKSTART" || Operation == "PREVIEW-SEEKEND" || Operation == "PREVIEW-FORWARD"
                       || Operation == "PREVIEW-BACKWARD" || Operation == "PREVIEW-TYPE" || Operation == "PREVIEW-SEEKTIMECODE"
                       || Operation == "PREVIEW-SETSCALE")
                {
                    //PacketDataToSend = ChannelObj.PreviewOperation(Operation.Split('-')[1] + "", Parameter);

                }
                else if (Operation == "PREVIEW-STATE")
                {
                    //PacketDataToSend = ChannelObj.PreviewState();
                }
                else if (Operation == "SWITCH-TO-BACKUP" || Operation == "SWITCH-TO-MAIN")
                {
                    //ChannelObj.SwitchClipPath(Parameter);
                    PacketDataToSend = General.ChannelName + $"^_^{Operation}^_^";
                }
                else
                {
                    PacketDataToSend = General.ChannelName + "^_^" + Operation + "^_^NACK";
                }
                SendCommand(Handler, PacketDataToSend, isClose, true);
            }
            catch (Exception Ex)
            {
                General.Log("[ClassPrograms](OnReciveHandler-TCP Packet) Error in Receive Packets : " + Ex.Message.ToString());
            }
        }


        #endregion

        #region "FORCED CLOSED"
        //changes by Akash to close the tray icon after closing console 

        [DllImport("Kernel32")]
        private static extern bool SetConsoleCtrlHandler(EventHandler handler, bool add);

        // A delegate type to be used as the handler routine  for SetConsoleCtrlHandler.
        private delegate bool EventHandler(CtrlType sig);
        static EventHandler _handler;

        // An enumerated type for the control messages sent to the handler routine.     
        enum CtrlType
        {
            CTRL_C_EVENT = 0,
            CTRL_BREAK_EVENT = 1,
            CTRL_CLOSE_EVENT = 2,
            CTRL_LOGOFF_EVENT = 5,
            CTRL_SHUTDOWN_EVENT = 6
        }
        private static bool Handler(CtrlType sig)
        {
            GC.Collect();
            General.Log("[ClassPrograms](Destructor) CLOUDX PREVIEW ENGINE CLOSE MANUALLY BY TASK BAR");
            notifyIcon.Dispose();
            Environment.Exit(Environment.ExitCode);
            return true;
        }
        private static void CrltKeyHandler(object sender, ConsoleCancelEventArgs args)
        {
            try
            {
                args.Cancel = true;
            }
            catch (Exception)
            { }
        }

        #endregion

        #region "Notification Icon / Menu / Close Button "

        public static void Set_App_Sequrity()
        {
            Thread th = new Thread(new ThreadStart(MoveOnSystomTray));
            th.Start();
            th.IsBackground = true;
        }

        public static void MoveOnSystomTray()
        {
            DeleteMenu(GetSystemMenu(GetConsoleWindow(), false), SC_CLOSE, MF_BYCOMMAND);
            notifyIcon.DoubleClick += (s, e) =>
            {
                Visible = !Visible;
                SetConsoleWindowVisibility(Visible);
            };
            notifyIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            notifyIcon.Visible = true;
            notifyIcon.Text = Application.ProductName;
            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Stop CloudX Preview Engine", null, (s, e) =>
            {
                if (DialogResult.OK == MessageBox.Show("Are you sure to close the CloudX Preview Engine !", "", MessageBoxButtons.OKCancel, MessageBoxIcon.Information))
                {
                    notifyIcon.Dispose();
                    //Log(GeneralConfiguration.ChannelName + " [ClassPrograms](MoveOnSystomTray) CloudX Preview Engine CLOSE MANUALLY BY ICON TRAY", GeneralConfiguration.ChannelName);
                    Environment.Exit(Environment.ExitCode);
                }
            }
            );

            notifyIcon.ContextMenuStrip = contextMenu;

            //change by akash
            if (AppCounter == 0)
            {
                AppCounter = 1;
                // Standard message loop to catch click-events on notify icon
                // Code after this method will be running only after Application.Exit()
                Application.Run();
            }
            //notifyIcon.Visible = false;
        }
        static NotifyIcon notifyIcon = new NotifyIcon();

        static bool Visible = true;
        [DllImport("user32.dll")]

        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll")]

        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        public static void SetConsoleWindowVisibility(bool visible)
        {
            IntPtr hWnd = FindWindow(null, Console.Title);
            if (hWnd != IntPtr.Zero)
            {
                if (visible) ShowWindow(hWnd, 1); //1 = SW_SHOWNORMAL           
                else ShowWindow(hWnd, 0); //0 = SW_HIDE               
            }
        }

        private const int MF_BYCOMMAND = 0x00000000;
        public const int SC_CLOSE = 0xF060;

        [DllImport("user32.dll")]
        public static extern int DeleteMenu(IntPtr hMenu, int nPosition, int wFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        private static extern IntPtr GetConsoleWindow();

        #endregion
    }

    public class StateObject
    {
        public Socket workSocket = null;
        public const int BufferSize = 1024;
        public byte[] buffer = new byte[BufferSize];
        public StringBuilder sb = new StringBuilder();
    }
}
