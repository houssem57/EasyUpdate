using EasyUpdate.Data.Entities;

namespace EasyUpdate.ViewModels
{
    public class OverviewViewModel
    {
        public bool HasApps { get; set; }

        // Running updates first, then pending ones by start time
        public List<ScheduledUpdate> Active { get; set; } = [];

        public List<ScheduledUpdate> Recent { get; set; } = [];
    }
}
