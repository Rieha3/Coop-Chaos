namespace Assets.Scripts.Debug
{
    using UnityEngine;
    public static class Debugger
    {
        private static DebugSO debugObject = null;
        private static bool initialized = false;
        static Debugger()
        {
            Init();
        }
        private static void Init()
        {
            try
            {
                debugObject = (DebugSO)Resources.Load("Debug");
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
            else if (debugObject.DebugStructs.Count == 0)
            {
                Debug.Log(message);
            }
            else if (debugObject.IsDebugging)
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
            else if(debugObject.DebugStructs.Count == 0)
            {
                Debug.Log(message);
            }
            else if (debugObject.IsDebugging)
            {
                SendMessage(message, debugType);
            }
        }

        private static void SendMessage(string message, DebugType debugType)
        {
            DebugStruct debugStruct = debugObject.FindDebugStruct(debugType);
            if(!debugStruct.enabled)
                return;

            string msg = "<color=#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(debugStruct.color) + ">" + message + "</color>";
            Debug.Log(msg);
        }
    }

}
