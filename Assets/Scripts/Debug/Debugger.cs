namespace Assets.Scripts.Debug
{
    using UnityEngine;
    public static class Debugger
    {
        public static DebugSO DebugObject { get; private set; } = null;
        private static bool initialized = false;
        static Debugger()
        {
            Init();
        }
        private static void Init()
        {
            try
            {
                DebugObject = (DebugSO)Resources.Load("Debug");
                initialized = true;
                Debug.Log("Debugger initialized");
            }
            catch
            {
                Debug.LogWarning("Debug object not found! Debugger will default to normal Debug.Log() !");
            }
        }

        public static void Log(string message)
        {
            if(!initialized)
            {
                Debug.Log(message);
            }
            else if (DebugObject.DebugStructs.Count == 0)
            {
                Debug.Log(message);
            }
            else if (DebugObject.IsDebugging)
            {
                SendMessage(message, DebugType.Normal);
            }
        }
        public static void Log(string message, DebugType debugType)
        {
            if (!initialized)
            {
                Debug.Log(message);
            }
            else if(DebugObject.DebugStructs.Count == 0)
            {
                Debug.Log(message);
            }
            else if (DebugObject.IsDebugging)
            {
                SendMessage(message, debugType);
            }
        }

        private static void SendMessage(string message, DebugType debugType)
        {
            DebugStruct debugStruct = DebugObject.FindDebugStruct(debugType);
            if(!debugStruct.enabled)
                return;

            string msg = "<color=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(debugStruct.color) + ">" + message + "</color>";
            Debug.Log(msg);
        }
    }

}
