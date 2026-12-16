using System.ComponentModel.DataAnnotations;

namespace EasyUpdate.ViewModels
{
    public class SoftwareAppViewModel
    {
        public int Id { get; set; }

        [Required, Display(Name = "Application name")]
        public string Name { get; set; }

        [Required, Display(Name = "Application folder path")]
        public string AppFolderPath { get; set; }

        [Required, Display(Name = "Deploy script path")]
        public string DeployScriptPath { get; set; }

        [Required, Display(Name = "Rollback script path")]
        public string RollbackScriptPath { get; set; }

        [Display(Name = "Current version")]
        public string CurrentVersion { get; set; }
    }
}
