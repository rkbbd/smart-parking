using SPSApps.Models.Parking;

namespace SPSApps.Models.Register
{
    public record HomeDTO(string Email, List<Building> Buildings, List<RequestParkingModelDTO> ParkingRequests);
    public record ConfirmDTO(string Email, Building Buildings, int isEmergency,int isAvailable, double WaitingTime);
    public record ParkingRequest(int Id, int IsEmergency, int Hour, double WaitingTime, int IsAvailable);

    public record RequestParkingDTO
    (
        List<RequestParkingModelDTO> RequestParkings,
        List<RequestParkingModelDTO> history
    );

    public class RequestParkingModelDTO : BaseModel<int>
    {
        public int BuildingId { get; set; }
        public string RequestUserEmail { get; set; }
        public decimal Fair { get; set; }
        public int IsActive { get; set; } //Confirmed
        public DateTime AccessTime { get; set; }
        public int Hour { get; set; }
        public Building Building { get; set; }
        public bool IsPaid { get; set; } = false; //Leave
        public int durationHour { get; set; }
        public int durationMinute { get; set; }
        public DateTime AccessTimeBDT { get; set; }
        public decimal TotalFair { get; set; }
    }
}
