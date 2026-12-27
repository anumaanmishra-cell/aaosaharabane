export type Role = "Family" | "Caregiver" | "AgencyAdmin" | "HospitalCoordinator" | "PlatformAdmin" | "PlatformVerifier" | "PlatformSupport" | "Elder";

export const ROLES: Role[] = ["Family", "Caregiver", "AgencyAdmin", "HospitalCoordinator", "PlatformAdmin", "PlatformVerifier", "PlatformSupport", "Elder"];

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  role: Role;
  fullName: string;
  email: string;
  requiresOtp?: boolean;
  challengeId?: string | null;
  devOtp?: string | null;
}

export interface ElderDto {
  id: number;
  fullName: string;
  age: number;
  gender?: string | null;
  address: string;
  city: string;
  conditions?: string | null;
  allergies?: string | null;
  emergencyContact?: string | null;
  consentHealth: boolean;
  consentPhotos: boolean;
  aadhaar?: string | null;
  aadhaarVerifiedAt?: string | null;
  aadhaarVerifiedName?: string | null;
}

export interface SosEventDto {
  id: number;
  elderId: number;
  elderName: string;
  ok: boolean;
  at: string;
  location?: string;
}

export interface BookingQuoteDto {
  providerName: string;
  mode: number;
  hoursOrDays: number;
  rate: number;
  subTotal: number;
  gst: number;
  gstEnabled: boolean;
  platformFee: number;
  orgCutPercent: number;
  orgCutAmount: number;
  total: number;
  cancellation: string;
}

export interface CaregiverCardDto {
  caregiverId: number;
  fullName: string;
  kind: number;
  agencyName?: string | null;
  councilName?: string | null;
  councilNumber?: string | null;
  trainingStatus?: string | null;
  policeOnFile: boolean;
  policeMatched: boolean;
  photoDocumentId?: number | null;
}

export interface ElderMeDto {
  elder: ElderDto;
  sos: SosEventDto[];
  episodeId?: number | null;
}

export interface DirectoryCaregiverDto {
  id: number;
  fullName: string;
  city: string;
  kind: number;
  languages: string;
  hourlyRate: number;
  liveInDayRate: number;
  liveInOk: boolean;
  rating?: number | null;
  identityReviewed?: boolean;
  councilListed?: boolean;
  policeLetter?: boolean;
  twelveHourRate?: number;
}

export interface DirectoryAgencyDto {
  id: number;
  name: string;
  city: string;
  hourlyRate: number;
  liveInDayRate: number;
  kycStatus?: number;
  gstOnFile?: boolean;
}

export interface CareRequestDto {
  id: number;
  elderId: number;
  elderName: string;
  caregiverId?: number | null;
  agencyId?: number | null;
  mode: number;
  startAt: string;
  endAt: string;
  notes?: string | null;
  status: number;
  instantBook: boolean;
}

export interface EpisodeDto {
  id: number;
  elderId: number;
  elderName: string;
  agencyId?: number | null;
  planTemplate: string;
  planNotes?: string | null;
  active: boolean;
  startDate: string;
}

export interface ShiftDto {
  id: number;
  episodeId: number;
  caregiverId: number;
  caregiverName: string;
  slotStart: string;
  slotEnd: string;
  status: number;
  replacementRequestedAt?: string | null;
  visitStatus?: number | null;
  checkInAt?: string | null;
  checkOutAt?: string | null;
  handoverNote?: string | null;
}

export interface CareLogDto {
  id: number;
  logDate: string;
  comfortScore: number;
  meals?: string | null;
  mobility?: string | null;
  note?: string | null;
  recordedAt?: string | null;
  authorUserId?: string | null;
}

export interface VitalDto {
  id: number;
  logDate: string;
  systolic?: number | null;
  diastolic?: number | null;
  pulse?: number | null;
  tempC?: number | null;
  sugar?: number | null;
  recordedAt?: string | null;
  authorUserId?: string | null;
}

export interface AdlDto {
  id: number;
  at: string;
  activity: string;
}

export interface MarDto {
  id: number;
  drug: string;
  dose: string;
  scheduledAt: string;
  status: number;
  witnessName?: string | null;
  recordedAt?: string | null;
  takenByElder?: boolean;
}

export interface IncidentDto {
  id: number;
  kind: number;
  note: string;
  at: string;
}

export interface InvoiceDto {
  id: number;
  number: string;
  total: number;
  tax: number;
  paymentStatus: number;
  paymentMode?: number | null;
  gstEnabledSnapshot: boolean;
  issuedAt: string;
  isCommission: boolean;
  elderName?: string | null;
  familyName?: string | null;
  orgCutPercent?: number;
  orgCutAmount?: number;
  staffShare?: number;
  platformFeeAmount?: number;
  serviceMode?: number;
  hasPaymentQr?: boolean;
  payeeName?: string | null;
  payeeUpi?: string | null;
  paymentNote?: string | null;
}

export interface KycDocDto {
  id: number;
  kind: string;
  label: string;
  contentType?: string | null;
  detailsMatch?: boolean;
}

export interface ReviewerCheckDto {
  kind: string;
  matched: boolean;
  note?: string | null;
  at: string;
}

export interface EducationDto {
  id: number;
  qualification: string;
  institute: string;
  yearCompleted: number;
  documentId?: number | null;
  detailsMatch: boolean;
}

export interface ExperienceDto {
  id: number;
  employer: string;
  roleTitle: string;
  startedOn: string;
  endedOn?: string | null;
  documentId?: number | null;
  detailsMatch: boolean;
}

export interface MyKycDto {
  caregiverId: number;
  status: number;
  reason?: string | null;
  agencyHandles: boolean;
  documents: KycDocDto[];
  kind: number;
  aadhaar?: string | null;
  aadhaarVerifiedAt?: string | null;
  aadhaarSource: number;
  aadhaarVerifiedName?: string | null;
  councilName?: string | null;
  councilNumber?: string | null;
  councilExpiry?: string | null;
  nuid?: string | null;
  education?: EducationDto[];
  experience?: ExperienceDto[];
  idKind?: number;
  offlineEkycDone?: boolean;
  isFresher?: boolean | null;
  councilCompletedAt?: string | null;
}

export interface OrgKycPackDto {
  kind: string;
  id: number;
  name: string;
  legalName?: string | null;
  pan?: string | null;
  gstin?: string | null;
  cin?: string | null;
  claimsClinicalNursing: boolean;
  status: number;
  reason?: string | null;
  documents: KycDocDto[];
  clinicalLicenceNo?: string | null;
  clinicalLicenceAuthority?: string | null;
  signerAadhaar?: string | null;
  aadhaarVerifiedAt?: string | null;
  aadhaarSource?: number;
  aadhaarVerifiedName?: string | null;
  staff?: StaffDto[] | null;
  entityType?: string | null;
  authorisedPersonName?: string | null;
  authorisedPersonDesignation?: string | null;
  authorisedPersonMobile?: string | null;
  authorisedPersonEmail?: string | null;
  clinicalLicenceExpiry?: string | null;
  servicesSavedAt?: string | null;
  submittedAt?: string | null;
  address?: string | null;
  city?: string | null;
  pincode?: string | null;
  houseNumber?: string | null;
  line1?: string | null;
  line2?: string | null;
  nearby?: string | null;
  countryId?: number | null;
  stateId?: number | null;
  districtId?: number | null;
  contactName?: string | null;
  contactPhone?: string | null;
  reviewerChecks?: ReviewerCheckDto[] | null;
}

export interface OrgKycQueueDto {
  kind: string;
  id: number;
  name: string;
  city: string;
  status: number;
  documentCount: number;
  submittedAt?: string | null;
}

export interface AdminKycQueueDto {
  id: number;
  fullName: string;
  phone: string;
  city: string;
  kind: number;
  documentCount: number;
}

export interface AdminKycPackDto {
  id: number;
  fullName: string;
  phone: string;
  city: string;
  kind: number;
  years: number;
  languages: string;
  gender?: string | null;
  hourlyRate: number;
  liveInDayRate: number;
  liveInOk: boolean;
  pan?: string | null;
  aadhaar?: string | null;
  idKind?: number;
  altIdNumber?: string | null;
  councilNumber?: string | null;
  councilExpiry?: string | null;
  councilName?: string | null;
  nuid?: string | null;
  aadhaarVerifiedAt?: string | null;
  aadhaarSource?: number;
  aadhaarVerifiedName?: string | null;
  aadhaarRef?: string | null;
  backgroundCheckFlag?: boolean;
  pincode?: string | null;
  houseNumber?: string | null;
  line1?: string | null;
  line2?: string | null;
  nearby?: string | null;
  country?: string | null;
  state?: string | null;
  district?: string | null;
  status: number;
  reason?: string | null;
  documents: KycDocDto[];
  education?: EducationDto[];
  experience?: ExperienceDto[];
  isFresher?: boolean | null;
  councilCompletedAt?: string | null;
  offlineEkycDone?: boolean;
  orgKind?: string | null;
  orgId?: number | null;
  orgName?: string | null;
  reviewerChecks?: ReviewerCheckDto[] | null;
}

export interface AuditDto {
  id: number;
  userId: string;
  userName: string;
  elderId?: number | null;
  elderName?: string | null;
  action: string;
  at: string;
  ip?: string | null;
}

export interface StaffDto {
  id: number;
  fullName: string;
  kind: number;
  kycStatus: number;
  phone?: string | null;
}

export const kycStatus = ["Pending", "Passed", "Failed"];
export const requestStatus = ["Open", "Accepted", "Declined", "Cancelled", "Booked"];
export const caregiverKind = ["Nurse", "Attendant", "Ayah", "Physio"];
export const visitStatus = ["Scheduled", "Checked in", "Checked out", "No-show", "Cancelled"];
