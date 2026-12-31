using Cfo.Cats.Application.Common.Models;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.Features.KeyValues.DTOs;
using Cfo.Cats.Application.Features.Notifications.DTOs;
using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Features.Tenants.DTOs;
using Cfo.Cats.Application.Features.Transfers.DTOs;
using Cfo.Cats.Domain.Entities;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Domain.Entities.Notifications;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Domain.Identity;
using Cfo.Cats.Domain.ValueObjects;

namespace Cfo.Cats.Application.Common.Mappings;

public sealed class ApplicationMappingRegister : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Note, NoteDto>();
        config.NewConfig<NoteDto, Note>()
            .TwoWays();

        config.NewConfig<KeyValue, KeyValueDto>()
            .TwoWays();

        config.NewConfig<Tenant, TenantDto>()
            .Map(destination => destination.Domains, source => source.Domains.Select(domain => domain.Domain))
            .Map(destination => destination.ParentId, source => source.Id.Substring(0, source.Id.Length - 2));

        config.NewConfig<Participant, ParticipantDto>()
            .Map(destination => destination.CalculatedConsentDate, source =>
                source.DateOfFirstConsent.HasValue
                    ? (DateTime?)source.DateOfFirstConsent.Value.ToDateTime(TimeOnly.MinValue)
                    : source.Consents
                        .OrderByDescending(consent => consent.Created)
                        .Select(consent => (DateTime?)consent.Lifetime.StartDate)
                        .FirstOrDefault());

        config.NewConfig<Consent, ConsentDto>()
            .Map(destination => destination.DocumentId, source => source.Document == null ? (Guid?)null : source.Document.Id)
            .Map(destination => destination.FileName, source => source.Document == null ? null : source.Document.Title)
            .Map(destination => destination.ConsentDate, source => source.Lifetime.StartDate)
            .Map(destination => destination.Version, source => source.Document == null ? null : source.Document.Version);

        config.NewConfig<ApplicationUser, ApplicationUserDto>()
            .Map(destination => destination.SuperiorName, source => source.Superior!.UserName)
            .Map(destination => destination.TenantName, source => source.Tenant!.Name)
            .Map(destination => destination.AssignedRoles, source => source.UserRoles.Select(role => role.Role.Name))
            .Map(destination => destination.PhoneNumber, source => source.PhoneNumber)
            .Map(destination => destination.LastLogin, source => source.LastLogin);

        config.NewConfig<ApplicationUserDto, ApplicationUser>()
            .Map(destination => destination.UserName, source => source.Email)
            .Ignore(destination => destination.Notes)
            .Ignore(destination => destination.Tenant)
            .Ignore(destination => destination.Superior)
            .AfterMapping((dto, entity) =>
            {
                foreach (var noteDto in dto.Notes)
                {
                    entity.AddNote(noteDto.Adapt<Note>(config));
                }
            });

        config.NewConfig<ParticipantIncomingTransferQueueEntry, IncomingTransferDto>()
            .Map(destination => destination.ParticipantId, source => source.ParticipantId)
            .Map(destination => destination.ParticipantFullName, source => source.Participant!.FirstName + " " + source.Participant.LastName)
            .Map(destination => destination.FromContract, source => source.FromContract == null ? null : source.FromContract.Description)
            .Map(destination => destination.ToContract, source => source.ToContract == null ? null : source.ToContract.Description)
            .Map(destination => destination.EnrolmentStatus, source => source.Participant!.EnrolmentStatus);

        config.NewConfig<ParticipantOutgoingTransferQueueEntry, OutgoingTransferDto>()
            .Map(destination => destination.ParticipantId, source => source.ParticipantId)
            .Map(destination => destination.ParticipantFullName, source => source.Participant!.FirstName + " " + source.Participant.LastName)
            .Map(destination => destination.FromContract, source => source.FromContract == null ? null : source.FromContract.Description)
            .Map(destination => destination.ToContract, source => source.ToContract == null ? null : source.ToContract.Description)
            .Map(destination => destination.EnrolmentStatus, source => source.Participant!.EnrolmentStatus)
            .Map(destination => destination.PreviousSupportWorkerName, source => source.PreviousOwner == null ? null : source.PreviousOwner.DisplayName);

        config.NewConfig<Notification, NotificationDto>();
    }
}
