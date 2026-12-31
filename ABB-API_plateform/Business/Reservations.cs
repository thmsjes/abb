using Abb.Data;
using static Abb.DTOs.ReservationDTOs;
using static Abb.DTOs.TransactionsDTO;

namespace Abb.Business
{
    public interface IReservations
    {
        Task<List<GetReservationResponseDTO>> GetAllReservationsByPropertyId(int propertyId);
        Task<GetReservationResponseDTO> GetReservationByNumber(string reservationNumber);
        Task<TransactionResponseDTO> CreateReservation(CreateReservationRequestDTO request);
        Task<TransactionResponseDTO> UpdateReservation(UpdateReservationRequestDTO request);
        Task<TransactionResponseDTO> DeleteReservation(int id);
    }
    
    public class ReservationsService(IReservationsClass reservationClass) : IReservations  // ⭐ Removed unused configuration parameter
    {
        public async Task<List<GetReservationResponseDTO>> GetAllReservationsByPropertyId(int propertyId)
        {
            return await reservationClass.GetAllReservationsByPropertyId(propertyId);
        }
        public async Task<GetReservationResponseDTO> GetReservationByNumber(string reservationNumber)
        {
            return await reservationClass.GetReservationByNumber(reservationNumber);
        }
        public async Task<bool> CheckIfReservationExists(string confirmationNumber)
        {
            GetReservationResponseDTO? reservation = await reservationClass.GetReservationByNumber(confirmationNumber);
            
            if (reservation != null && reservation.Id > 0)
            {
                return true;
            }
            
            return false;
        }

        public async Task<TransactionResponseDTO> CreateReservation(CreateReservationRequestDTO request)
        {
            bool exists = await CheckIfReservationExists(request.ConfirmationNumber);
            
            if (exists)
            {
                return await UpdateReservation(new UpdateReservationRequestDTO
                {
                    ConfirmationNumber = request.ConfirmationNumber,
                    CustomerId = request.CustomerId,
                    PropertyId = request.PropertyId,
                    StaffId = request.StaffId,
                    CheckInDate = request.CheckInDate,
                    CheckoutDate = request.CheckoutDate,
                    LockCode = request.LockCode,
                    ReservationFrom = request.ReservationFrom,
                    CleaningDateTime = request.CleaningDateTime,
                    GuestCount = request.GuestCount,
                    Dogs = request.Dogs
                });
            }

            return await reservationClass.CreateReservation(request);
        }

        public async Task<TransactionResponseDTO> UpdateReservation(UpdateReservationRequestDTO request)
        {
            return await reservationClass.UpdateReservationByNumber(request);
        }

        public async Task<TransactionResponseDTO> DeleteReservation(int id)
        {
            return await reservationClass.DeleteReservation(id);
        }
    }
}