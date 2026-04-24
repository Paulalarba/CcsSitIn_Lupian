namespace ALARBA_SITIN_SYSTEM.Models
{
    public class EvaluationViewModel
    {
        public int RecordId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public DateTime SessionDate { get; set; }
        public bool HasViolation { get; set; }
        public string? ViolationDetails { get; set; }
        public string? Feedback { get; set; }
        public int PointsChange { get; set; }
    }
}
