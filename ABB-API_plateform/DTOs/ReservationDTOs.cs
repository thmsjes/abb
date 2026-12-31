namespace Abb.DTOs
{
    public class ReservationDTOs
    {
        public class CreateReservationRequestDTO
        {
            public string ConfirmationNumber { get; set; }
            public int CustomerId { get; set; }
            public int PropertyId { get; set; }
            public int StaffId { get; set; }
            public DateOnly? CheckInDate { get; set; }
            public DateOnly? CheckoutDate{ get; set; }
            public string? LockCode{ get; set; }
            public string? ReservationFrom { get; set; }
            public DateTime? CleaningDateTime { get; set; }
            public int GuestCount { get; set; }
            public bool Dogs { get; set; }
        }
        public class UpdateReservationRequestDTO
        {
            public string ConfirmationNumber { get; set; } = string.Empty;

            private int? _customerId;
            public int? CustomerId { get => _customerId; set { _customerId = value; HasCustomerId = true; } }

            private int? _propertyId;
            public int? PropertyId { get => _propertyId; set { _propertyId = value; HasPropertyId = true; } }

            private int? _staffId;
            public int? StaffId { get => _staffId; set { _staffId = value; HasStaffId = true; } }

            private DateOnly? _checkInDate;
            public DateOnly? CheckInDate { get => _checkInDate; set { _checkInDate = value; HasCheckInDate = true; } }

            private DateOnly? _checkoutDate;
            public DateOnly? CheckoutDate { get => _checkoutDate; set { _checkoutDate = value; HasCheckoutDate = true; } }

            private string? _lockCode;
            public string? LockCode { get => _lockCode; set { _lockCode = value; HasLockCode = true; } }

            private string? _reservationFrom;
            public string? ReservationFrom { get => _reservationFrom; set { _reservationFrom = value; HasReservationFrom = true; } }

            private DateTime? _cleaningDateTime;
            public DateTime? CleaningDateTime { get => _cleaningDateTime; set { _cleaningDateTime = value; HasCleaningDateTime = true; } }

            private int? _guestCount;
            public int? GuestCount { get => _guestCount; set { _guestCount = value; HasGuestCount = true; } }

            private bool? _dogs;
            public bool? Dogs { get => _dogs; set { _dogs = value; HasDogs = true; } }

            [System.Text.Json.Serialization.JsonIgnore] public bool HasCustomerId { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasPropertyId { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasStaffId { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasCheckInDate { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasCheckoutDate { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasLockCode { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasReservationFrom { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasCleaningDateTime { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasGuestCount { get; private set; }
            [System.Text.Json.Serialization.JsonIgnore] public bool HasDogs { get; private set; }
        }

        public class GetReservationResponseDTO
        {
            public int Id { get; set; }
            public string ConfirmationNumber { get; set; }
            public int CustomerId { get; set; }
            public int PropertyId { get; set; }
            public int StaffId { get; set; }
            public DateOnly? CheckInDate { get; set; }
            public DateOnly? CheckoutDate{ get; set; }
            public string? LockCode{ get; set; }
            public string? ReservationFrom { get; set; }
            public DateTime? CleaningDateTime { get; set; }
            public int GuestCount { get; set; }
            public bool Dogs { get; set; }
        }


    }
}
