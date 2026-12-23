using Temiang.Avicenna.Common.BPJS.Antrian;

namespace Temiang.Avicenna.Bridging
{
    internal static class AntrolTaskQueueProcessor
    {
        internal static bool QueueEnabled { get { return AntrolTaskQueueService.QueueEnabled; } }
        internal static bool EmrQueueEnabled { get { return AntrolTaskQueueService.EmrQueueEnabled; } }
        internal static bool PharmacyQueueEnabled { get { return AntrolTaskQueueService.PharmacyQueueEnabled; } }

        internal static string ScheduleManualTask(string booking, int task, long eventMs)
        {
            return AntrolTaskQueueService.ScheduleManualTask(booking, task, eventMs);
        }

        internal static void EnqueueAttendance(string booking, int task, long eventMs)
        {
            AntrolTaskQueueService.EnqueueAttendance(booking, task, eventMs);
        }

        internal static AntrolTaskQueueService.PharmacyRoute RecordPharmacy(string booking, string prescriptionNo, int task, long eventMs)
        {
            return AntrolTaskQueueService.RecordPharmacy(booking, prescriptionNo, task, eventMs);
        }

        public static int Run(string booking = null)
        {
            return AntrolTaskQueueService.Run(booking);
        }
    }
}
