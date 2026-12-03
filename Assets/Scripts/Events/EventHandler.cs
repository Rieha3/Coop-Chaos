namespace Assets.Scripts.Events
{
    using System.Collections.Generic;
    using UnityEngine;
    public static class EventHandler
    {
        private static IEvent[] events;
        private static Object[] eventObjs;

        private static List<IEvent> eventList = new();
        private static bool initialized = false;

        static EventHandler()
        {
            Init();
        }

        private static void Init()
        {
            try
            {
                eventObjs = Resources.LoadAll("EventChannels", typeof(IEvent));
                foreach (var item in eventObjs)
                {
                    eventList.Add((IEvent)item);
                }
                initialized = true;
                Debug.Log("Events found: " + eventList.Count);
            }
            catch
            {
                Debug.LogWarning("Event objects not found!");
            }
        }

        public static void RegisterToEvent()
        {
   
        }
    }
}
