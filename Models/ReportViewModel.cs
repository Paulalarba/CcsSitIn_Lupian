using System;
using System.Collections.Generic;

namespace ALARBA_SITIN_SYSTEM.Models
{
    public class ReportViewModel
    {
        // Filter Parameters
        public string ReportType { get; set; } = "SitIn";
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(-30);
        public DateTime EndDate { get; set; } = DateTime.Today;
        public string? StudentSearch { get; set; }
        public string? Course { get; set; }
        public string? StatusFilter { get; set; } // e.g., "Completed", "Ongoing", "Evaluated"
        public bool? HasViolation { get; set; } // null = all, true = only violations, false = clean

        // Summary Stats
        public int TotalRecords { get; set; }
        public int TotalPoints { get; set; }
        public int TotalViolations { get; set; }

        // The resulting data
        public List<ReportItem> ReportData { get; set; } = new();
    }

    public class ReportItem
    {
        public string StudentName { get; set; } = "";
        public string StudentId { get; set; } = "";
        public string Date { get; set; } = "";
        public string Column1 { get; set; } = ""; // Duration / Status / Points
        public string Column2 { get; set; } = ""; // Time In / Time Slot / Course
        public string Column3 { get; set; } = ""; // Time Out / Lab / Year
        public string Column4 { get; set; } = ""; // Eval Status / Feedback
        public string Column5 { get; set; } = ""; // Extra Detail
    }
}
