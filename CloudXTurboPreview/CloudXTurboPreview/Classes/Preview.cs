using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CloudXTurboPreview
{
    class Preview
    {
        public Preview()
        {
            //Create the render object
            General.RenderObj = new Render();
        }

        public string PreviewOperation(string Operation, string OperationValue)
        {
            string LogDetails = string.Empty;
            string LogStart = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss") + "\t";
            string Response = General.ChannelName + "^_^PREVIEW-" + Operation + "^_^";
            try
            {
                LogDetails = "[ClassPreview](PreviewOperation) Request Received For Preview " + Operation + " with " + OperationValue + " values.";

                if (string.Compare(General.PreviewState, "Stop", true) != 0)
                {
                    if (Operation == "JOGF" || Operation == "JOGB" && General.PreviewState == "Pause")
                    {
                        //ObjClassRender.FrameJogging(Operation);
                        return Response = Response + "ACK";
                    }
                    else if (string.Compare(Operation, "PAUSE", true) == 0 && string.Compare(General.PreviewState, "Running", true) == 0)
                    {
                        General.PreviewState = "Pause";
                        //if (GeneralConfiguration.ExternalSubtitle)
                        //{
                        //    SendSubTitlesOut(SubtitleOutState.STOP.ToString(), "");
                        //}
                        return Response + "Preview Paused";
                    }
                    else if (string.Compare(Operation, "CONTINUE", true) == 0 && string.Compare(General.PreviewState, "Pause", true) == 0)
                    {
                        General.PreviewState = "Running";

                        return Response + "Preview Running";
                    }
                    else if (string.Compare(Operation, "SEEK", true) == 0 && string.Compare(General.PreviewState, "Running", true) == 0)
                    {

                        //long timeframe = GetFrameFromTime(ActualSom);
                        //string CurrentTime = GetTimeFromFrame(timeframe + Convert.ToInt64(OperationValue));
                       

                        //ObjClassRender.PreviewOperation(Operation, OperationValue);
                        Response = Response + "ACK";
                        return Response;
                    }
                    //ObjClassRender.PreviewOperation(Operation, OperationValue);
                    Response = Response + "ACK";
                    return Response;
                }
                return Response + "Not in running mode!";
            }
            catch (Exception Ex)
            {
                LogDetails = LogDetails + "\n" + LogStart + "[ClassPreview](PreviewOperation) Error in operation : " + Ex.Message;
                return Response = Response + "NACK";
            }
            finally
            {
               General.Log(LogDetails);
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
}
