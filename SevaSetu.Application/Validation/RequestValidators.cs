using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;

namespace SevaSetu.Application.Validation;

public sealed class RequestValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null) continue;
            var validatorType = typeof(IValidator<>).MakeGenericType(arg.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
                continue;
            var result = await validator.ValidateAsync(new ValidationContext<object>(arg), context.HttpContext.RequestAborted);
            if (!result.IsValid)
                throw new AppException(string.Join(" ", result.Errors.Select(e => e.ErrorMessage)));
        }
        await next();
    }
}

public class AddressInputValidator : AbstractValidator<AddressInput>
{
    public AddressInputValidator()
    {
        RuleFor(x => x.City).NotEmpty();
        RuleFor(x => x.Pincode).NotEmpty().Length(6);
        RuleFor(x => x.Line1).NotEmpty();
        RuleFor(x => x.CountryId).GreaterThan(0);
        RuleFor(x => x.StateId).GreaterThan(0);
        RuleFor(x => x.DistrictId).GreaterThan(0);
    }
}

public class AuthRequestValidator : AbstractValidator<AuthRequest>
{
    public AuthRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class LoginByPhoneRequestValidator : AbstractValidator<LoginByPhoneRequest>
{
    public LoginByPhoneRequestValidator()
    {
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator() { }
}

public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator() => RuleFor(x => x.Identifier).NotEmpty();
}

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty();
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).Must(PasswordRule.IsStrong).WithMessage(PasswordRule.Message);
    }
}

public class RegisterFamilyRequestValidator : AbstractValidator<RegisterFamilyRequest>
{
    public RegisterFamilyRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Password).Must(PasswordRule.IsStrong).WithMessage(PasswordRule.Message);
        RuleFor(x => x.Address).NotNull().SetValidator(new AddressInputValidator());
        RuleFor(x => x.AcceptedTerms).Equal(true).WithMessage("Accept the terms to create an account.");
    }
}

public class RegisterCaregiverRequestValidator : AbstractValidator<RegisterCaregiverRequest>
{
    public RegisterCaregiverRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Password).Must(PasswordRule.IsStrong).WithMessage(PasswordRule.Message);
        RuleFor(x => x.Address).NotNull().SetValidator(new AddressInputValidator());
        RuleFor(x => x.Pan).NotEmpty();
        RuleFor(x => x.AcceptedTerms).Equal(true).WithMessage("Accept the terms to create an account.");
        RuleFor(x => x).Custom((req, ctx) => ValidatorGuards.Catch(ctx, () =>
        {
            LookupService.RequirePan(req.Pan);
            LookupService.RequireClinicalCouncil(req.Kind, req.CouncilName, req.CouncilNumber, req.CouncilExpiry);
            LookupService.RequireIdentity(req.Aadhaar, req.AadhaarConsent, req.IdKind, req.AltIdNumber);
        }));
    }
}

public class RegisterAgencyRequestValidator : AbstractValidator<RegisterAgencyRequest>
{
    public RegisterAgencyRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.AgencyName).NotEmpty();
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Password).Must(PasswordRule.IsStrong).WithMessage(PasswordRule.Message);
        RuleFor(x => x.Address).NotNull().SetValidator(new AddressInputValidator());
        RuleFor(x => x.AcceptedTerms).Equal(true).WithMessage("Accept the terms to create an account.");
        RuleFor(x => x).Custom((req, ctx) => ValidatorGuards.Catch(ctx, () =>
        {
            LookupService.RequirePan(req.Pan);
            LookupService.RequireGstin(req.Gstin);
            LookupService.RequireClinicalLicence(req.ClaimsClinicalNursing, req.ClinicalLicenceNo, req.ClinicalLicenceAuthority);
        }));
    }
}

public class RegisterHospitalRequestValidator : AbstractValidator<RegisterHospitalRequest>
{
    public RegisterHospitalRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.HospitalName).NotEmpty();
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Password).Must(PasswordRule.IsStrong).WithMessage(PasswordRule.Message);
        RuleFor(x => x.Address).NotNull().SetValidator(new AddressInputValidator());
        RuleFor(x => x.AcceptedTerms).Equal(true).WithMessage("Accept the terms to create an account.");
        RuleFor(x => x).Custom((req, ctx) => ValidatorGuards.Catch(ctx, () =>
        {
            LookupService.RequirePan(req.Pan);
            LookupService.RequireGstin(req.Gstin);
            LookupService.RequireClinicalLicence(req.ClaimsClinicalNursing, req.ClinicalLicenceNo, req.ClinicalLicenceAuthority);
        }));
    }
}

public class RegisterElderRequestValidator : AbstractValidator<RegisterElderRequest>
{
    public RegisterElderRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.Phone).NotEmpty();
        RuleFor(x => x.Password).Must(PasswordRule.IsStrong).WithMessage(PasswordRule.Message);
        RuleFor(x => x.Age).GreaterThanOrEqualTo(18);
        RuleFor(x => x.Address).NotNull().SetValidator(new AddressInputValidator());
        RuleFor(x => x.AcceptedTerms).Equal(true).WithMessage("Accept the terms to create an account.");
        RuleFor(x => x.ConsentHealth).Equal(true).WithMessage("Health-data consent is required.");
        RuleFor(x => x).Custom((req, ctx) => ValidatorGuards.Catch(ctx, () =>
            LookupService.RequireIdentity(req.Aadhaar, req.AadhaarConsent, req.IdKind, req.AltIdNumber)));
    }
}

public class KycDecisionRequestValidator : AbstractValidator<KycDecisionRequest>
{
    public KycDecisionRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Status == Domain.KycStatus.Failed);
    }
}

public class PracticeLicenceRequestValidator : AbstractValidator<PracticeLicenceRequest>
{
    public PracticeLicenceRequestValidator()
    {
        RuleFor(x => x.CouncilName).NotEmpty().MinimumLength(3);
        RuleFor(x => x.CouncilNumber).NotEmpty().MinimumLength(3);
        RuleFor(x => x.CouncilExpiry).Must(d => d.Date >= DateTime.UtcNow.Date).WithMessage("Council expiry must be today or later.");
    }
}

public class OrgLicenceRequestValidator : AbstractValidator<OrgLicenceRequest>
{
    public OrgLicenceRequestValidator() =>
        RuleFor(x => x).Custom((req, ctx) => ValidatorGuards.Catch(ctx, () =>
            LookupService.RequireClinicalLicence(req.ClaimsClinicalNursing, req.ClinicalLicenceNo, req.ClinicalLicenceAuthority, req.ClinicalLicenceExpiry, requireExpiry: true)));
}

public class OrgProfileRequestValidator : AbstractValidator<OrgProfileRequest>
{
    public OrgProfileRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.LegalName).NotEmpty();
        RuleFor(x => x).Custom((req, ctx) => ValidatorGuards.Catch(ctx, () =>
        {
            var entity = LookupService.RequireEntityType(req.EntityType);
            LookupService.RequirePan(req.Pan);
            LookupService.RequireGstin(req.Gstin);
            LookupService.RequireCin(entity, req.Cin);
        }));
    }
}

public class OrgAuthorisedPersonRequestValidator : AbstractValidator<OrgAuthorisedPersonRequest>
{
    public OrgAuthorisedPersonRequestValidator() =>
        RuleFor(x => x).Custom((req, ctx) => ValidatorGuards.Catch(ctx, () =>
        {
            LookupService.RequirePersonName(req.Name, "authorised person name");
            LookupService.RequirePersonName(req.Designation, "designation");
            LookupService.RequireMobile(req.Mobile);
            LookupService.RequireEmail(req.Email);
        }));
}

public class ElderRequestValidator : AbstractValidator<ElderRequest>
{
    public ElderRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.Age).GreaterThanOrEqualTo(18);
        RuleFor(x => x.City).NotEmpty();
        RuleFor(x => x.Address).NotEmpty();
        RuleFor(x => x.ConsentHealth).Equal(true).WithMessage("Health-data consent is required.");
    }
}

public class CreateCareRequestValidator : AbstractValidator<CreateCareRequest>
{
    public CreateCareRequestValidator()
    {
        RuleFor(x => x.ElderId).GreaterThan(0);
        RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt);
    }
}

public class SaveCareLogRequestValidator : AbstractValidator<SaveCareLogRequest>
{
    public SaveCareLogRequestValidator() => RuleFor(x => x.ComfortScore).InclusiveBetween(1, 10);
}

public class SaveVitalRequestValidator : AbstractValidator<SaveVitalRequest>
{
    public SaveVitalRequestValidator() => RuleFor(x => x.Pulse).InclusiveBetween(0, 250).When(x => x.Pulse is not null);
}

public class AddAdlRequestValidator : AbstractValidator<AddAdlRequest>
{
    public AddAdlRequestValidator() => RuleFor(x => x.Activity).NotEmpty().MaximumLength(80);
}

public class AddMarRequestValidator : AbstractValidator<AddMarRequest>
{
    public AddMarRequestValidator()
    {
        RuleFor(x => x.Drug).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Dose).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Status).IsInEnum();
    }
}

public class AddIncidentRequestValidator : AbstractValidator<AddIncidentRequest>
{
    public AddIncidentRequestValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Note).NotEmpty().MaximumLength(500);
    }
}

public class IssueInvoiceRequestValidator : AbstractValidator<IssueInvoiceRequest>
{
    public IssueInvoiceRequestValidator()
    {
        RuleFor(x => x.HoursOrDays).GreaterThan(0).LessThanOrEqualTo(10000);
        RuleFor(x => x.PeriodEnd).GreaterThanOrEqualTo(x => x.PeriodStart);
        RuleFor(x => x.Service).IsInEnum().When(x => x.Service is not null);
    }
}

public class PayInvoiceRequestValidator : AbstractValidator<PayInvoiceRequest>
{
    public PayInvoiceRequestValidator() => RuleFor(x => x.Mode).IsInEnum();
}

public class ChargesRequestValidator : AbstractValidator<ChargesRequest>
{
    public ChargesRequestValidator()
    {
        RuleFor(x => x.HourlyRate).GreaterThan(0).LessThanOrEqualTo(100000);
        RuleFor(x => x.TwelveHourRate).GreaterThan(0).LessThanOrEqualTo(100000);
        RuleFor(x => x.LiveInDayRate).GreaterThan(0).LessThanOrEqualTo(100000);
    }
}

public class OrgCutRequestValidator : AbstractValidator<OrgCutRequest>
{
    public OrgCutRequestValidator() => RuleFor(x => x.StaffCutPercent).InclusiveBetween(10, 50);
}

public class PaymentDetailsRequestValidator : AbstractValidator<PaymentDetailsRequest>
{
    public PaymentDetailsRequestValidator()
    {
        RuleFor(x => x.UpiId).MaximumLength(100);
        RuleFor(x => x.PayeeName).MaximumLength(120);
        RuleFor(x => x.Note).MaximumLength(240);
    }
}

public class UpdatePlanRequestValidator : AbstractValidator<UpdatePlanRequest>
{
    public UpdatePlanRequestValidator() => RuleFor(x => x.PlanTemplate).NotEmpty().MaximumLength(40);
}

public class BlockCalendarRequestValidator : AbstractValidator<BlockCalendarRequest>
{
    public BlockCalendarRequestValidator() => RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt);
}

public class ReplaceShiftRequestValidator : AbstractValidator<ReplaceShiftRequest>
{
    public ReplaceShiftRequestValidator() => RuleFor(x => x.NewCaregiverId).GreaterThan(0);
}

public class PushSubscribeRequestValidator : AbstractValidator<PushSubscribeRequest>
{
    public PushSubscribeRequestValidator()
    {
        RuleFor(x => x.Endpoint).NotEmpty();
        RuleFor(x => x.P256dh).NotEmpty();
        RuleFor(x => x.Auth).NotEmpty();
    }
}

public class RateRequestValidator : AbstractValidator<RateRequest>
{
    public RateRequestValidator() => RuleFor(x => x.Stars).InclusiveBetween(1, 5);
}

public class ConsumableRequestValidator : AbstractValidator<ConsumableRequest>
{
    public ConsumableRequestValidator()
    {
        RuleFor(x => x.ElderId).GreaterThan(0);
        RuleFor(x => x.Item).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public class HospitalPacketRequestValidator : AbstractValidator<HospitalPacketRequest>
{
    public HospitalPacketRequestValidator()
    {
        RuleFor(x => x.ElderId).GreaterThan(0);
        RuleFor(x => x.Diagnosis).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Meds).NotEmpty().MaximumLength(500);
    }
}

public class GstSettingsRequestValidator : AbstractValidator<GstSettingsRequest>
{
    public GstSettingsRequestValidator() =>
        RuleFor(x => x.Gstin).NotEmpty().When(x => x.GstEnabled);
}

public class CheckInRequestValidator : AbstractValidator<CheckInRequest>
{
    public CheckInRequestValidator() => RuleFor(x => x.Note).MaximumLength(500);
}

public class BranchRequestValidator : AbstractValidator<BranchRequest>
{
    public BranchRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
    }
}

public class OrgAssignRequestValidator : AbstractValidator<OrgAssignRequest>
{
    public OrgAssignRequestValidator()
    {
        RuleFor(x => x.ElderId).GreaterThan(0);
        RuleFor(x => x.CaregiverId).GreaterThan(0);
        RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt);
    }
}

public class ShareHospitalRequestValidator : AbstractValidator<ShareHospitalRequest>
{
    public ShareHospitalRequestValidator()
    {
        RuleFor(x => x.ElderId).GreaterThan(0);
        RuleFor(x => x.HospitalId).GreaterThan(0);
    }
}

public class DeleteAccountRequestValidator : AbstractValidator<DeleteAccountRequest>
{
    public DeleteAccountRequestValidator() =>
        RuleFor(x => x.Confirm).Equal(true).WithMessage("Confirm account deletion.");
}

public class DisableUserRequestValidator : AbstractValidator<DisableUserRequest>
{
    public DisableUserRequestValidator() => RuleFor(x => x.UserId).NotEmpty();
}

file static class ValidatorGuards
{
    public static void Catch<T>(ValidationContext<T> ctx, Action check)
    {
        try { check(); }
        catch (AppException ex) { ctx.AddFailure(ex.Message); }
    }
}
