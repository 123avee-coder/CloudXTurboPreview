using MFORMATSLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CloudXTurboPreview
{
    
    class Render
    {
        //Reader for file Play
		MFReaderClass PreviewReader;
        //For Reader 
        M_AV_PROPS M_AvProps;

        //NDI Master OutPut
        MFRendererClass NDIRendererOut;
        //SDI Master OutPut
        MFRendererClass SDIRendererOut;

        //For Video Frame
        MFFrame VideoFrame = null;

        //Render List
        List<string> ListViewRenderers = new List<string>();
        public Render()
        {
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
                    General.Log("[ClassRenderer](Constructor) Start NDI Line with Name : " + General.ChannelName );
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

            #endregion
            Task.Run(() => Automation());

        }

        public void Automation()
        {
            while (true)
            {
                lock (General.LockAutomationThread)
                {
                    try
                    {
                        GetPreviewFrame();
                            
                        if (VideoFrame != null)
                        {
                            M_TIME mTime;
                            VideoFrame.MFTimeGet(out mTime);
                            General.PreviewCurrentFrame = mTime.tcFrame.nExtraCounter;
                           
                            SetPreviewFrame();
                        }
                    }
                    catch (Exception Ex)
                    {
                        General.Log("[ClassRender](AutomationThread) Error in Main Thread : " + Ex.Message.ToString());
                    }
                    finally
                    {
                        if (VideoFrame != null)
                        {
                            if (Marshal.IsComObject(VideoFrame))
                            {
                                Marshal.ReleaseComObject(VideoFrame);
                            }
                            VideoFrame = null;
                        }
                    }
                }
                Thread.Sleep(1);
            }
        }




        public string GetPreviewData()
        {
            string ForwardState = string.Empty;
            string XFactor = string.Empty;
            try
            {
                //if (ObjClassRender.PreviewOutput)
                //{
                //    ForwardState = "";
                //    if (string.Compare(ObjClassRender.XPreviewProperty, "reverse=true", true) == 0)
                //    {
                //        ForwardState = "REVERSE";
                //    }
                //    XFactor = (ObjClassRender.XFactor * -1).ToString();
                //}
                
                return true + "~" + General.PreviewState.ToUpper() + "-" + General.PreviewDefaultOutputFormat + "~" + "" + "~" + General.SegmentedPreviewCurrentFrame.ToString() + "~" + XFactor + "~" + ForwardState + "~" + General.ActualSom + "~" + General.CurrentEngineType + "~" + General.FileValidationCheckPerFrame + "~" + General.IsValidateFromMedialooks;
            }
            catch (Exception)
            {
                return "";
            }
        }

        public void LoadPreviewFile(string FilePath)
        {
            try
            {
                PreviewReader.ReaderOpen(FilePath, "");

                (PreviewReader as IMFProps).PropsSet("audio_track", "all");
            }
            catch { }
        }

        private void GetPreviewFrame()
        {
            try
            {
                if (General.PreviewState == "Running")
                {
                    PreviewReader.IMFSource_SourceFrameGet( -1, out VideoFrame, General.XPreviewProperty);
                }
                //if (PreviewState == "Running")
                //{
                    
                //}
                //else 
                //{
                //    PreviewReader.IMFSource_SourceFrameConvertedGetByNumber(ref PM_AvProps, cueSegmentStartTime, -1, out PreviewVideoFrame, XPreviewProperty);
                //}

                //if (PreviewState.ToUpper() != "STOP")
                //{
                //    M_TIME mTime;
                //    VideoFrame.MFTimeGet(out mTime);
                //    //if (XPreviewProperty == "reverse=true" && PreviewCurrentFrame <= 0)
                //    //{
                //    //    XPreviewProperty = "";
                //    //}
                //    //if (PreviewState == "Running")
                //    //{
                //    //    PreviewCurrentFrame = mTime.tcFrame.nExtraCounter;
                //    //    cueSegmentStartTime = mTime.tcFrame.nExtraCounter;
                //    //    SegmentedPreviewCurrentFrame = PreviewCurrentFrame - SegmentStartTime;
                //    //    if (SegmentedPreviewCurrentFrame >= Duration)
                //    //    {
                //    //        SegmentedPreviewCurrentFrame = Duration;
                //    //        PreviewState = "Pause";
                //    //    }
                //    //    else if (SegmentedPreviewCurrentFrame < 0)
                //    //    {
                //    //        SegmentedPreviewCurrentFrame = 0; PreviewState = "Stop";
                //    //    }
                //    //    if ((mTime.eFFlags & eMFrameFlags.eMFF_Last) != 0)
                //    //    {

                //    //        Marshal.ReleaseComObject(VideoFrame);
                //    //    }
                //    //}
                //}
            }
            catch (Exception)
            {

                throw;
            }
        }

        private void SetPreviewFrame()
        {
            try
            {
                //MASTER OUT
                if (General.IsPreviewNDIOut)
                {
                    try
                    {
                        NDIRendererOut.ReceiverFramePut(VideoFrame, -1, "");
                    }
                    catch { }
                }

                if (General.IsPreviewSDIOut)
                {
                    try
                    {
                        SDIRendererOut.ReceiverFramePut(VideoFrame, -1, "");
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

        private void FillRenderers()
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

        public  void InitVideoScaleFormats()
        {
            //M_AvProps = new M_AV_PROPS();
            //M_AvProps.vidProps.eVideoFormat = (eMVideoFormat)Enum.Parse(typeof(eMVideoFormat), General.PreviewDefaultOutputFormat);
        }
    }
}
