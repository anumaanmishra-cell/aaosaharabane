namespace SevaSetu.Application.Dtos;

public record AuthRequest(string Email, string Password);
public record LoginByPhoneRequest(string Phone, string Password);
public record RefreshRequest(string? RefreshToken);
public record AuthResponse(string AccessToken, string RefreshToken, string Role, string FullName, string Email, bool RequiresOtp = false, string? ChallengeId = null, string? DevOtp = null);
public record AdminOtpRequest(string ChallengeId, string Code);
public record ForgotPasswordRequest(string Identifier);
public record ResetPasswordRequest(string Identifier, string Token, string NewPassword);
public record ForgotPasswordResponse(string Message, string? DevResetToken = null);
public record LaunchCheckDto(int DemoLoginCount, List<string> DemoLogins, bool SeedDemoUsers, bool JwtKeyIsDevelopmentDefault, string Environment);

public record AddressInput(int CountryId, int StateId, int DistrictId, string City, string Pincode, string HouseNumber, string Line1, string? Line2, string? Nearby);
public record RegisterRoleDto(int Id, string Code, string DisplayName);
public record GeoCountryDto(int Id, string Name, string Iso2);
public record GeoStateDto(int Id, string Name, string Code, int CountryId);
public record GeoDistrictDto(int Id, string Name, int StateId);

public record RegisterFamilyRequest(string FullName, string Phone, string Password, AddressInput Address, bool AcceptedTerms = false, bool ConsentWhatsApp = false, bool ConsentHealthRecords = false);
public record RegisterCaregiverRequest(
    string FullName, string Phone, string Password, AddressInput Address, string Pan, string? Aadhaar, CaregiverKind Kind, int Years, string? Languages, string? Gender, decimal HourlyRate, bool LiveInOk,
    bool AcceptedTerms = false, bool AadhaarConsent = false, string? IdKind = null, string? AltIdNumber = null, string? CouncilName = null, string? CouncilNumber = null, DateTime? CouncilExpiry = null, string? Nuid = null, bool ConsentWhatsApp = false);
public record RegisterAgencyRequest(string FullName, string Phone, string Password, string AgencyName, string LegalName, AddressInput Address, string Pan, string Gstin, string? SignerAadhaar, bool AcceptedTerms = false, bool AadhaarConsent = false, string? Cin = null, bool ClaimsClinicalNursing = false, string? ClinicalLicenceNo = null, string? ClinicalLicenceAuthority = null, bool ConsentWhatsApp = false);
public record RegisterHospitalRequest(string FullName, string Phone, string Password, string HospitalName, string LegalName, AddressInput Address, string Pan, string Gstin, string? SignerAadhaar, bool AcceptedTerms = false, bool AadhaarConsent = false, string? Cin = null, bool ClaimsClinicalNursing = false, string? ClinicalLicenceNo = null, string? ClinicalLicenceAuthority = null, bool ConsentWhatsApp = false);
public record RegisterElderRequest(string FullName, string Phone, string Password, AddressInput Address, string? Aadhaar, int Age, string? Gender, string? Conditions, string? Allergies, bool AcceptedTerms = false, bool AadhaarConsent = false, string? IdKind = null, string? AltIdNumber = null, bool ConsentHealth = false, bool ConsentPhotos = false, bool ConsentWhatsApp = false);

public record KycDecisionRequest(KycStatus Status, string? Reason);
public record ReviewerCheckRequest(string Kind, bool Matched, string? Note);
public record ReviewerCheckDto(string Kind, bool Matched, string? Note, DateTime At);
public record KycDocDto(int Id, string Kind, string Label, string? ContentType, bool DetailsMatch = false);
public record EducationDto(int Id, string Qualification, string Institute, int YearCompleted, int? DocumentId, bool DetailsMatch);
public record ExperienceDto(int Id, string Employer, string RoleTitle, DateTime StartedOn, DateTime? EndedOn, int? DocumentId, bool DetailsMatch);
public record FresherRequest(bool IsFresher);
public record MyKycDto(
    int CaregiverId, KycStatus Status, string? Reason, bool AgencyHandles, List<KycDocDto> Documents,
    CaregiverKind Kind, string? Aadhaar, DateTime? AadhaarVerifiedAt, AadhaarSource AadhaarSource, string? AadhaarVerifiedName,
    string? CouncilName, string? CouncilNumber, DateTime? CouncilExpiry, string? Nuid,
    List<EducationDto>? Education = null, List<ExperienceDto>? Experience = null,
    IdentityKind IdKind = IdentityKind.Aadhaar, bool OfflineEkycDone = false, bool? IsFresher = null, DateTime? CouncilCompletedAt = null);
public record AadhaarCheckDto(string Aadhaar, DateTime AadhaarVerifiedAt, AadhaarSource AadhaarSource, string AadhaarVerifiedName);
public record PracticeLicenceRequest(string CouncilName, string CouncilNumber, DateTime CouncilExpiry, string? Nuid);
public record OrgLicenceRequest(bool ClaimsClinicalNursing, string? ClinicalLicenceNo, string? ClinicalLicenceAuthority, DateTime? ClinicalLicenceExpiry = null);
public record OrgProfileRequest(string Name, string LegalName, string EntityType, string Pan, string Gstin, string? Cin, AddressInput Address);
public record OrgAuthorisedPersonRequest(string Name, string Designation, string Mobile, string Email);
public record AdminKycQueueDto(int Id, string FullName, string Phone, string City, CaregiverKind Kind, int DocumentCount);
public record AdminKycPackDto(
    int Id,
    string FullName,
    string Phone,
    string City,
    CaregiverKind Kind,
    int Years,
    string Languages,
    string? Gender,
    decimal HourlyRate,
    decimal LiveInDayRate,
    bool LiveInOk,
    string? Pan,
    string? Aadhaar,
    IdentityKind IdKind,
    string? AltIdNumber,
    string? CouncilNumber,
    DateTime? CouncilExpiry,
    bool BackgroundCheckFlag,
    string? Pincode,
    string? HouseNumber,
    string? Line1,
    string? Line2,
    string? Nearby,
    string? Country,
    string? State,
    string? District,
    KycStatus Status,
    string? Reason,
    List<KycDocDto> Documents,
    string? CouncilName = null,
    string? Nuid = null,
    DateTime? AadhaarVerifiedAt = null,
    AadhaarSource AadhaarSource = AadhaarSource.None,
    string? AadhaarVerifiedName = null,
    string? AadhaarRef = null,
    List<EducationDto>? Education = null,
    List<ExperienceDto>? Experience = null,
    bool? IsFresher = null,
    DateTime? CouncilCompletedAt = null,
    bool OfflineEkycDone = false,
    string? OrgKind = null,
    int? OrgId = null,
    string? OrgName = null,
    List<ReviewerCheckDto>? ReviewerChecks = null);
public record DisableUserRequest(string UserId, bool IsActive);
public record AdminUserDto(string Id, string FullName, string Email, string Phone, bool IsActive, string Role);
public record OrgKycQueueDto(string Kind, int Id, string Name, string City, KycStatus Status, int DocumentCount, DateTime? SubmittedAt = null);
public record OrgKycPackDto(
    string Kind, int Id, string Name, string? LegalName, string? Pan, string? Gstin, string? Cin, bool ClaimsClinicalNursing, KycStatus Status, string? Reason, List<KycDocDto> Documents,
    string? ClinicalLicenceNo = null, string? ClinicalLicenceAuthority = null, string? SignerAadhaar = null, DateTime? AadhaarVerifiedAt = null, AadhaarSource AadhaarSource = AadhaarSource.None, string? AadhaarVerifiedName = null, List<StaffDto>? Staff = null,
    string? EntityType = null, string? AuthorisedPersonName = null, string? AuthorisedPersonDesignation = null, string? AuthorisedPersonMobile = null, string? AuthorisedPersonEmail = null,
    DateTime? ClinicalLicenceExpiry = null, DateTime? ServicesSavedAt = null, DateTime? SubmittedAt = null,
    string? Address = null, string? City = null, string? Pincode = null, string? HouseNumber = null, string? Line1 = null, string? Line2 = null, string? Nearby = null,
    int? CountryId = null, int? StateId = null, int? DistrictId = null, string? ContactName = null, string? ContactPhone = null,
    List<ReviewerCheckDto>? ReviewerChecks = null);
public record ShareHospitalRequest(int ElderId, int HospitalId);
public record HospitalPickDto(int Id, string Name, string City, KycStatus KycStatus);
public record DeleteAccountRequest(bool Confirm);

public record DirectoryCaregiverDto(int Id, string FullName, string City, CaregiverKind Kind, string Languages, string? Gender, decimal HourlyRate, decimal LiveInDayRate, bool LiveInOk, double? Rating, int? AgencyId, string? AgencyName, bool IdentityReviewed = false, bool CouncilListed = false, bool PoliceLetter = false, decimal TwelveHourRate = 0);
public record DirectoryAgencyDto(int Id, string Name, string City, decimal HourlyRate, decimal LiveInDayRate, KycStatus KycStatus = KycStatus.Pending, bool GstOnFile = false);

public record ElderDto(int Id, string FullName, int Age, string? Gender, string Address, string City, string? Conditions, string? Allergies, string? EmergencyContact, bool ConsentHealth, bool ConsentPhotos, string? Aadhaar = null, DateTime? AadhaarVerifiedAt = null, string? AadhaarVerifiedName = null);
public record ElderRequest(string FullName, int Age, string? Gender, string Address, string City, string? Conditions, string? Allergies, string? EmergencyContact, bool ConsentHealth, bool ConsentPhotos);
public record SosEventDto(int Id, int ElderId, string ElderName, bool Ok, DateTime At, string Location = "not shared");
public record ConsentRequest(bool ConsentHealth, bool ConsentPhotos);
public record BookingQuoteDto(string ProviderName, CareMode Mode, decimal HoursOrDays, decimal Rate, decimal SubTotal, decimal Gst, bool GstEnabled, decimal PlatformFee, decimal OrgCutPercent, decimal OrgCutAmount, decimal Total, string Cancellation);
public record CaregiverCardDto(int CaregiverId, string FullName, int Kind, string? AgencyName, string? CouncilName, string? CouncilNumber, string? TrainingStatus, bool PoliceOnFile, bool PoliceMatched, int? PhotoDocumentId);
public record ElderMeDto(ElderDto Elder, List<SosEventDto> Sos, int? EpisodeId);

public record CareRequestDto(int Id, int ElderId, string ElderName, int? CaregiverId, int? AgencyId, CareMode Mode, DateTime StartAt, DateTime EndAt, string? Notes, RequestStatus Status, bool InstantBook);
public record CreateCareRequest(int ElderId, int? CaregiverId, int? AgencyId, CareMode Mode, DateTime StartAt, DateTime EndAt, string? Notes, string? Preferences, bool InstantBook);

public record EpisodeDto(int Id, int ElderId, string ElderName, int? AgencyId, string PlanTemplate, string? PlanNotes, bool Active, DateTime StartDate);
public record ShiftDto(int Id, int EpisodeId, int CaregiverId, string CaregiverName, DateTime SlotStart, DateTime SlotEnd, ShiftStatus Status, DateTime? ReplacementRequestedAt, VisitStatus? VisitStatus, DateTime? CheckInAt, DateTime? CheckOutAt, string? HandoverNote = null);
public record CalendarBlockDto(int Id, DateTime StartAt, DateTime EndAt);
public record PhotoDto(int Id, string Kind, string Url, DateTime At);
public record ConsumableDto(int Id, int ElderId, string Item, int Quantity, DateTime At);
public record VapidPublicDto(string? PublicKey);
public record VisitDto(int Id, int ShiftId, VisitStatus Status, DateTime? CheckInAt, DateTime? CheckOutAt, string? Note);
public record CareLogDto(int Id, DateTime LogDate, int ComfortScore, string? Meals, string? Mobility, string? Note, DateTime? RecordedAt = null, string? AuthorUserId = null);
public record VitalDto(int Id, DateTime LogDate, decimal? Systolic, decimal? Diastolic, decimal? Pulse, decimal? TempC, decimal? Sugar, DateTime? RecordedAt = null, string? AuthorUserId = null);
public record AdlDto(int Id, DateTime At, string Activity);
public record MarDto(int Id, string Drug, string Dose, DateTime ScheduledAt, MarStatus Status, string? WitnessName, DateTime? RecordedAt = null, bool TakenByElder = false);
public record IncidentDto(int Id, IncidentKind Kind, string Note, DateTime At, string? AuthorUserId = null);
public record WoundNoteDto(int Id, string Note, string AuthorUserId, DateTime At);
public record WoundNoteRequest(string Note);
public record FamilyNoticeDto(int Id, string Message, DateTime At);
public record DeskTicketDto(int Id, string Kind, string Detail, string Status, DateTime OpenedAt, DateTime? AcknowledgedAt, DateTime? ClosedAt);
public record DeskTicketRequest(string Kind, string Detail);
public record OrgOpsRequest(string? ManpowerLicence, string? SlaNote);
public record OrgSuspendRequest(string Kind, int Id, bool Suspended);
public record InvoiceDto(int Id, string Number, decimal Total, decimal Tax, PaymentStatus PaymentStatus, PaymentMode? PaymentMode, bool GstEnabledSnapshot, DateTime IssuedAt, bool IsCommission, string? ElderName = null, string? FamilyName = null, decimal OrgCutPercent = 0, decimal OrgCutAmount = 0, decimal StaffShare = 0, decimal PlatformFeeAmount = 0, CareMode ServiceMode = CareMode.Hourly, bool HasPaymentQr = false, string? PayeeName = null, string? PayeeUpi = null, string? PaymentNote = null);
public record HospitalPacketDto(string Diagnosis, string Meds, DateTime? FollowUpOn, string? DoctorName = null, string? DoctorRegNo = null, string? RedFlagNotes = null, bool HasDischargeFile = false);
public record BranchDto(int Id, string Name, string City);
public record StaffDto(int Id, string FullName, CaregiverKind Kind, KycStatus KycStatus, string? Phone = null);
public record OccupancyDto(int HoursRostered, int HoursBilled);
public record AuditDto(int Id, string UserId, string UserName, int? ElderId, string? ElderName, string Action, DateTime At, string? Ip = null);
public record RatingDto(int Stars, string? Comment, string? RaterRole = null, string? RaterName = null, DateTime? At = null);
public record OrgElderPickDto(int Id, string FullName, int Age, string City, int FamilyId, string FamilyName);
public record OrgFamilyPickDto(int Id, string FullName, string Phone, List<OrgElderPickDto> Elders);
public record OrgAssignRequest(int ElderId, int CaregiverId, DateTime StartAt, DateTime EndAt);
public record OrgVisitDto(int Id, int ShiftId, string ElderName, string FamilyName, string CaregiverName, DateTime SlotStart, DateTime SlotEnd, VisitStatus Status, DateTime? CheckInAt, DateTime? CheckOutAt, string? Note);
public record OrgFeedbackDto(int Id, int Stars, string? Comment, string RaterRole, string RaterName, string ElderName, string CaregiverName, DateTime At);
public record OrgStaffCreatedDto(int CaregiverId, string FullName, string Phone);
public record SosDto(int ElderId, bool Ok);
public record WhatsAppOptOutDto(bool OptOut);
public record FamilyExportDto(List<ElderDto> Elders, List<EpisodeDto> Episodes, List<CareLogDto> Logs, List<MarDto>? Mar = null, List<VitalDto>? Vitals = null, List<IncidentDto>? Incidents = null, List<InvoiceDto>? Invoices = null);

public record SaveCareLogRequest(int ComfortScore, string? Meals, string? Mobility, string? Note);
public record SaveVitalRequest(decimal? Systolic, decimal? Diastolic, decimal? Pulse, decimal? TempC, decimal? Sugar);
public record AddAdlRequest(string Activity);
public record AddMarRequest(string Drug, string Dose, DateTime ScheduledAt, MarStatus Status, string? WitnessName);
public record AddIncidentRequest(IncidentKind Kind, string Note);
public record IssueInvoiceRequest(DateTime PeriodStart, DateTime PeriodEnd, decimal HoursOrDays, bool LiveIn, CareMode? Service = null);
public record PayInvoiceRequest(PaymentMode Mode);
public record ChargesDto(decimal HourlyRate, decimal TwelveHourRate, decimal LiveInDayRate);
public record ChargesRequest(decimal HourlyRate, decimal TwelveHourRate, decimal LiveInDayRate);
public record OrgCutDto(decimal StaffCutPercent);
public record OrgCutRequest(decimal StaffCutPercent);
public record PaymentDetailsDto(string? UpiId, string? PayeeName, string? Note, bool HasQr);
public record PaymentDetailsRequest(string? UpiId, string? PayeeName, string? Note);
public record UpdatePlanRequest(string PlanTemplate, string? PlanNotes);
public record BlockCalendarRequest(DateTime StartAt, DateTime EndAt);
public record ReplaceShiftRequest(int NewCaregiverId);
public record PushSubscribeRequest(string Endpoint, string P256dh, string Auth);
public record RateRequest(int Stars, string? Comment);
public record ConsumableRequest(int ElderId, string Item, int Quantity);
public record HospitalPacketRequest(int ElderId, string Diagnosis, string Meds, DateTime? FollowUpOn, int? AgencyId, int? CaregiverId, string? DoctorName = null, string? DoctorRegNo = null, string? RedFlagNotes = null);
public record GstSettingsRequest(
    bool GstEnabled,
    string? Gstin,
    string? LegalName,
    string? Address,
    string? Pan,
    string Sac,
    bool InterState,
    decimal GstRatePercent,
    int? PlaceOfSupplyStateId,
    string? InvoicePrefix,
    decimal CgstPercent = 0,
    decimal SgstPercent = 0,
    decimal IgstPercent = 0);
public record BranchRequest(string Name, string City);
public record CheckInRequest(string? Note);
