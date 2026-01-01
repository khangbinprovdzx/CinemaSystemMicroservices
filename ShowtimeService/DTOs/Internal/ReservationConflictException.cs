// ShowtimeService/Exceptions/ReservationConflictException.cs
using System;
using System.Collections.Generic;
using ShowtimeService.DTOs.Internal;

namespace ShowtimeService.Exceptions
{
    /// <summary>
    /// Exception khi user có reservation conflict
    /// </summary>
    public class ReservationConflictException : Exception
    {
        public List<UserReservationSummaryDto> ExistingReservations { get; set; }
        public int ActiveReservationsCount { get; set; }

        public ReservationConflictException(
            string message, 
            List<UserReservationSummaryDto> existingReservations)
            : base(message)
        {
            ExistingReservations = existingReservations;
            ActiveReservationsCount = existingReservations.Count;
        }
    }
}