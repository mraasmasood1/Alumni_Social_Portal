using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using System.Web.Http.ModelBinding;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Microsoft.Owin.Security.OAuth;
using SocialPortal.Models;
using SocialPortal.Providers;
using SocialPortal.Results;
using SocialPortal.BLL;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.IO;
using CsvHelper;

namespace SocialPortal.Controllers
{
    [Authorize]
    [RoutePrefix("api/Account")]
    public class AccountController : ApiController
    {
        private const string LocalLoginProvider = "Local";
        private ApplicationUserManager _userManager;

        public AccountController()
        {
        }

        public AccountController(ApplicationUserManager userManager,
            ISecureDataFormat<AuthenticationTicket> accessTokenFormat)
        {
            UserManager = userManager;
            AccessTokenFormat = accessTokenFormat;
        }

        public ApplicationUserManager UserManager
        {
            get
            {
                return _userManager ?? Request.GetOwinContext().GetUserManager<ApplicationUserManager>();
            }
            private set
            {
                _userManager = value;
            }
        }

        public ISecureDataFormat<AuthenticationTicket> AccessTokenFormat { get; private set; }

        // GET api/Account/UserInfo
        [HostAuthentication(DefaultAuthenticationTypes.ExternalBearer)]
        [Route("UserInfo")]
        public UserInfoViewModel GetUserInfo()
        {
            ExternalLoginData externalLogin = ExternalLoginData.FromIdentity(User.Identity as ClaimsIdentity);
            UserInfoViewModel m = new UserInfoViewModel();

            m.AspNetUserID = User.Identity.GetUserId();
            m.Email = User.Identity.GetUserName();
            m.HasRegistered = externalLogin == null;
            m.LoginProvider = externalLogin != null ? externalLogin.LoginProvider : null;
            using (Entities e = new Entities())
            {
                var res = e.Users.First(a => a.AspNetUserID == m.AspNetUserID);
                m.FirstName = res.FirstName;
                m.LastName = res.LastName;
                m.InstituteID = res.InstituteID;
                m.UserTypeID = res.UserTypeID;
                m.UserTypeTitle = res.UserTypeTitle;
                m.UserID = res.UserID;
                m.UserImageName = res.UserImageName;
            }
            return m;

        }

        // POST api/Account/Logout
        [Route("Logout")]
        public IHttpActionResult Logout()
        {
            Authentication.SignOut(CookieAuthenticationDefaults.AuthenticationType);
            return Ok();
        }

        // GET api/Account/ManageInfo?returnUrl=%2F&generateState=true
        [Route("ManageInfo")]
        public async Task<ManageInfoViewModel> GetManageInfo(string returnUrl, bool generateState = false)
        {
            IdentityUser user = await UserManager.FindByIdAsync(User.Identity.GetUserId());

            if (user == null)
            {
                return null;
            }

            List<UserLoginInfoViewModel> logins = new List<UserLoginInfoViewModel>();

            foreach (IdentityUserLogin linkedAccount in user.Logins)
            {
                logins.Add(new UserLoginInfoViewModel
                {
                    LoginProvider = linkedAccount.LoginProvider,
                    ProviderKey = linkedAccount.ProviderKey
                });
            }

            if (user.PasswordHash != null)
            {
                logins.Add(new UserLoginInfoViewModel
                {
                    LoginProvider = LocalLoginProvider,
                    ProviderKey = user.UserName,
                });
            }

            return new ManageInfoViewModel
            {
                LocalLoginProvider = LocalLoginProvider,
                Email = user.UserName,
                Logins = logins,
                ExternalLoginProviders = GetExternalLogins(returnUrl, generateState)
            };
        }

        // POST api/Account/ChangePassword
        [Route("ChangePassword")]
        public async Task<IHttpActionResult> ChangePassword(ChangePasswordBindingModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            IdentityResult result = await UserManager.ChangePasswordAsync(User.Identity.GetUserId(), model.OldPassword,
                model.NewPassword);

            if (!result.Succeeded)
            {
                return GetErrorResult(result);
            }

            return Ok();
        }

        // POST api/Account/SetPassword
        [Route("SetPassword")]
        public async Task<IHttpActionResult> SetPassword(SetPasswordBindingModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            IdentityResult result = await UserManager.AddPasswordAsync(User.Identity.GetUserId(), model.NewPassword);

            if (!result.Succeeded)
            {
                return GetErrorResult(result);
            }

            return Ok();
        }

        // POST api/Account/AddExternalLogin
        [Route("AddExternalLogin")]
        public async Task<IHttpActionResult> AddExternalLogin(AddExternalLoginBindingModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            Authentication.SignOut(DefaultAuthenticationTypes.ExternalCookie);

            AuthenticationTicket ticket = AccessTokenFormat.Unprotect(model.ExternalAccessToken);

            if (ticket == null || ticket.Identity == null || (ticket.Properties != null
                && ticket.Properties.ExpiresUtc.HasValue
                && ticket.Properties.ExpiresUtc.Value < DateTimeOffset.UtcNow))
            {
                return BadRequest("External login failure.");
            }

            ExternalLoginData externalData = ExternalLoginData.FromIdentity(ticket.Identity);

            if (externalData == null)
            {
                return BadRequest("The external login is already associated with an account.");
            }

            IdentityResult result = await UserManager.AddLoginAsync(User.Identity.GetUserId(),
                new UserLoginInfo(externalData.LoginProvider, externalData.ProviderKey));

            if (!result.Succeeded)
            {
                return GetErrorResult(result);
            }

            return Ok();
        }

        // POST api/Account/RemoveLogin
        [Route("RemoveLogin")]
        public async Task<IHttpActionResult> RemoveLogin(RemoveLoginBindingModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            IdentityResult result;

            if (model.LoginProvider == LocalLoginProvider)
            {
                result = await UserManager.RemovePasswordAsync(User.Identity.GetUserId());
            }
            else
            {
                result = await UserManager.RemoveLoginAsync(User.Identity.GetUserId(),
                    new UserLoginInfo(model.LoginProvider, model.ProviderKey));
            }

            if (!result.Succeeded)
            {
                return GetErrorResult(result);
            }

            return Ok();
        }

        // GET api/Account/ExternalLogin
        [OverrideAuthentication]
        [HostAuthentication(DefaultAuthenticationTypes.ExternalCookie)]
        [AllowAnonymous]
        [Route("ExternalLogin", Name = "ExternalLogin")]
        public async Task<IHttpActionResult> GetExternalLogin(string provider, string error = null)
        {
            if (error != null)
            {
                return Redirect(Url.Content("~/") + "#error=" + Uri.EscapeDataString(error));
            }

            if (!User.Identity.IsAuthenticated)
            {
                return new ChallengeResult(provider, this);
            }

            ExternalLoginData externalLogin = ExternalLoginData.FromIdentity(User.Identity as ClaimsIdentity);

            if (externalLogin == null)
            {
                return InternalServerError();
            }

            if (externalLogin.LoginProvider != provider)
            {
                Authentication.SignOut(DefaultAuthenticationTypes.ExternalCookie);
                return new ChallengeResult(provider, this);
            }

            ApplicationUser user = await UserManager.FindAsync(new UserLoginInfo(externalLogin.LoginProvider,
                externalLogin.ProviderKey));

            bool hasRegistered = user != null;

            if (hasRegistered)
            {
                Authentication.SignOut(DefaultAuthenticationTypes.ExternalCookie);

                ClaimsIdentity oAuthIdentity = await user.GenerateUserIdentityAsync(UserManager,
                   OAuthDefaults.AuthenticationType);
                ClaimsIdentity cookieIdentity = await user.GenerateUserIdentityAsync(UserManager,
                    CookieAuthenticationDefaults.AuthenticationType);

                AuthenticationProperties properties = ApplicationOAuthProvider.CreateProperties(user.UserName);
                Authentication.SignIn(properties, oAuthIdentity, cookieIdentity);
            }
            else
            {
                IEnumerable<Claim> claims = externalLogin.GetClaims();
                ClaimsIdentity identity = new ClaimsIdentity(claims, OAuthDefaults.AuthenticationType);
                Authentication.SignIn(identity);
            }

            return Ok();
        }

        // GET api/Account/ExternalLogins?returnUrl=%2F&generateState=true
        [AllowAnonymous]
        [Route("ExternalLogins")]
        public IEnumerable<ExternalLoginViewModel> GetExternalLogins(string returnUrl, bool generateState = false)
        {
            IEnumerable<AuthenticationDescription> descriptions = Authentication.GetExternalAuthenticationTypes();
            List<ExternalLoginViewModel> logins = new List<ExternalLoginViewModel>();

            string state;

            if (generateState)
            {
                const int strengthInBits = 256;
                state = RandomOAuthStateGenerator.Generate(strengthInBits);
            }
            else
            {
                state = null;
            }

            foreach (AuthenticationDescription description in descriptions)
            {
                ExternalLoginViewModel login = new ExternalLoginViewModel
                {
                    Name = description.Caption,
                    Url = Url.Route("ExternalLogin", new
                    {
                        provider = description.AuthenticationType,
                        response_type = "token",
                        client_id = Startup.PublicClientId,
                        redirect_uri = new Uri(Request.RequestUri, returnUrl).AbsoluteUri,
                        state = state
                    }),
                    State = state
                };
                logins.Add(login);
            }

            return logins;
        }

        //Object For Alumnis
        //       {
        //"InstituteID": 1,
        // "UserTypeID": 2,
        // "UserTypeTitle": "Alumni",
        // "UserAddedBy": "IT team",
        // "isFromInstitute": true,
        // "AlumniStudentsList": [] }


        // POST api/Account/RegisterBulkUsers
        [AllowAnonymous]
        [Route("RegisterBulkUsers")]
        public async Task<string> RegisterBulkUsers(AccountUserHelper.UserProfileHelperForAlumniOrAdmin model)
        {
            DataTable UserDT = new DataTable();
            DataTable AlumniDT = new DataTable();

            UserDT.Columns.AddRange(new DataColumn[]
                {
                    new DataColumn("AspNetUserID",typeof(string)),new DataColumn("StudentID",typeof(long)),new DataColumn("FirstName",typeof(string)),new DataColumn("LastName",typeof(string)),new DataColumn("FullName",typeof(string)),
                    new DataColumn("PresentAddressCountryID",typeof(int)),new DataColumn("PresentAddressCountryTitle",typeof(string)),
                    new DataColumn("PresentAddressStateID",typeof(int)),new DataColumn("PresentAddressStateTitle",typeof(string)),
                    new DataColumn("PresentAddressCityID",typeof(int)),new DataColumn("PresentAddressCityTitle",typeof(string)),
                    new DataColumn("PresentAddressAreaID",typeof(int)),new DataColumn("PresentAddressAreaTitle",typeof(string)),
                    new DataColumn("PresentStreetAddress",typeof(string)),
                    new DataColumn("PermanentAddressCountryID",typeof(int)),new DataColumn("PermanentAddressCountryTitle",typeof(string)),
                    new DataColumn("PermanentAddressStateID",typeof(int)),new DataColumn("PermanentAddressStateTitle",typeof(string)),
                    new DataColumn("PermanentAddressCityID",typeof(int)),new DataColumn("PermanentAddressCityTitle",typeof(string)),
                    new DataColumn("PermanentAddressAreaID",typeof(int)),new DataColumn("PermanentAddressAreaTitle",typeof(string)),
                    new DataColumn("PermanentStreetAddress",typeof(string)),
                    new DataColumn("ProfileCompletionPercentage",typeof(float)),new DataColumn("ContactNumber",typeof(string)),new DataColumn("ContactNumber2",typeof(string)),
                    new DataColumn("InstituteID",typeof(int)),new DataColumn("UserTypeID",typeof(int)),new DataColumn("UserTypeTitle",typeof(string)),new DataColumn("UserAddedBy",typeof(string))
                }
                );

            AlumniDT.Columns.AddRange(new DataColumn[]
                {
                    new DataColumn("StudentID",typeof(long )),new DataColumn("UserID",typeof(string)), new DataColumn("FirstName",typeof(string) ),new DataColumn("LastName",typeof(string)),new DataColumn("Surname ",typeof(string)),
                    new DataColumn("DOB" ,typeof(DateTime )),new DataColumn("GenderID",typeof(int )),new DataColumn("DisplayPicture",typeof(string)),new DataColumn("AddedDateTime ",typeof(DateTime )),new DataColumn("Status",typeof(bool ) ),
                    new DataColumn("PROGRAM_ID",typeof(float )),new DataColumn("TRNNO",typeof(float ) ),new DataColumn("TRNDATE ",typeof(string)),new DataColumn("STUDENT_ID",typeof(double)),/*replace*/
                    new DataColumn("FORM_NO ",typeof(string)),new DataColumn("AYID",typeof(float )),new DataColumn("AY_DESC ",typeof(string)),new DataColumn("CAMPAIGN_ID ",typeof(float )),new DataColumn("CAMPAIGN_NAME ",typeof(string) ),
                    new DataColumn("CAMPAIGN_SHORT_NAME ",typeof(string) ),new DataColumn("CMPCODE ",typeof(float )),new DataColumn("CMPNAME ",typeof(string)),new DataColumn("CMP_SHORT_NAME",typeof(string) ),
                    new DataColumn("SEGCODE ",typeof(float )),new DataColumn("SEGNAME ",typeof(string)),new DataColumn("SEG_SHORT_NAME",typeof(string) ),new DataColumn("ACCOUNT_NO",typeof(string) ),
                    new DataColumn("FYID",typeof(float )),new DataColumn("INQ_TYPE",typeof(float )),new DataColumn("INQ_TYPE_DESC ",typeof(string) ),new DataColumn("INQUIRY_TYPE",typeof(string) ),
                    new DataColumn("INQUIRY_TYPE_DESC ",typeof(string) ),new DataColumn("ADMISSION_TYPE",typeof(float )),new DataColumn("ADMISSION_TYPE_DESC ",typeof(string) ),new DataColumn("PRINCIPAL_VERIFY",typeof(float ) ),
                    new DataColumn("PRINCIPAL_VERIFY_DATE ",typeof(string) ),new DataColumn("SHIFT_ID",typeof(string)),new DataColumn("SHIFT_DESC",typeof(string)),new DataColumn("PART",typeof(float ) ),
                    new DataColumn("PRE_FLAG",typeof(float ) ),new DataColumn("PRE_FLAG_DATE ",typeof(string)),new DataColumn("PRE_FLAG_UCODE",typeof(string)),new DataColumn("HEIGHT",typeof(string) ),
                    new DataColumn("WAIST ",typeof(string) ),new DataColumn("FIRST_NAME",typeof(string)),new DataColumn("LAST_NAME ",typeof(string)),new DataColumn("FULL_NAME ",typeof(string)),
                    new DataColumn("DOB1",typeof(string)),new DataColumn("GENDER",typeof(string)),new DataColumn("GENDER_DESC ",typeof(string)),new DataColumn("FORMB_CNIC",typeof(string)),
                    new DataColumn("EMAIL_ADDRESS ",typeof(string)),new DataColumn("PIC_PATH",typeof(string)),new DataColumn("MOBILE_NO ",typeof(string)),new DataColumn("LANDLINE_NO ",typeof(string)),
                    new DataColumn("FATHER_NAME ",typeof(string)),new DataColumn("FATHER_MOBILE_NO",typeof(string)),new DataColumn("FATHER_CNIC ",typeof(string)),new DataColumn("MOTHER_NAME ",typeof(string)),new DataColumn("MOTHER_MOBILE_NO",typeof(string)),
                    new DataColumn("MOTHER_CNIC ",typeof(string)),new DataColumn("GUARDIAN_NAME ",typeof(string)),new DataColumn("GUARDIAN_CNIC ",typeof(string)),new DataColumn("GUARDIAN_MOBILE_NO",typeof(string)),
                    new DataColumn("SMS_MOBILE_NO_TYPE",typeof(string)),new DataColumn("SMS_MOBILE_NO_TYPE_DESC ",typeof(string)),new DataColumn("SMS_MOBILE_NO ",typeof(string)),new DataColumn("SMS_MOBILE_NO_CNIC",typeof(string)),
                    new DataColumn("KINSHIP_STUDENT_ID",typeof(string)),new DataColumn("SIBLING_STUDENT_ID",typeof(string)),new DataColumn("SECTION_ID",typeof(float ) ),new DataColumn("SECTION_NAME",typeof(string) ),
                    new DataColumn("SECTION_SHORT_NAME",typeof(string) ),new DataColumn("ROLL_NO ",typeof(float )),new DataColumn("FEE_ID",typeof(float )),new DataColumn("ADMISSION_FEE ",typeof(float )),
                    new DataColumn("MISC_FEE",typeof(float )),new DataColumn("TUTION_FEE",typeof(float )),new DataColumn("TOTAL_FEE ",typeof(float )),new DataColumn("ADMISSION_DISCOUNT",typeof(float )),
                    new DataColumn("MISC_DISCOUNT ",typeof(float )),new DataColumn("TUTION_DISCOUNT ",typeof(float )),new DataColumn("TOTAL_DISCOUNT",typeof(float )),new DataColumn("PAYABLE_ADMISSION_FEE ",typeof(float )),
                    new DataColumn("PAYABLE_MISC_FEE",typeof(float )),new DataColumn("PAYABLE_TUTION_FEE",typeof(float )),new DataColumn("TOTAL_PAYABLE_ADMISSION_FEE ",typeof(float )),new DataColumn("TOTAL_PAYABLE_TUTION_FEE",typeof(float )),
                    new DataColumn("TOTAL_PAYABLE_TUTION_MISC_FEE ",typeof(float )),new DataColumn("STRUCKOFF_FLAG",typeof(bool ) ),new DataColumn("STRUCKOFF_BY",typeof(string) ),new DataColumn("STRUCKOFF_DATE",typeof(string) ),
                    new DataColumn("PROMOTE_FLAG",typeof(bool ) ),new DataColumn("PROMOTE_BY",typeof(float ) ),new DataColumn("PROMOTE_DATE",typeof(string) ),new DataColumn("PASSOUT_FLAG",typeof(bool ) ),new DataColumn("PASSOUT_BY",typeof(string) ),
                    new DataColumn("PASSOUT_DATE",typeof(string) ),new DataColumn("LEFT_FLAG ",typeof(bool ) ),new DataColumn("LEFT_BY ",typeof(string) ),new DataColumn("LEFT_DATE ",typeof(string) ),new DataColumn("DROPOFF_FLAG",typeof(bool ) ),
                    new DataColumn("DROPOFF_DATE",typeof(string) ),new DataColumn("DROPOFF_BY",typeof(string) ),new DataColumn("TRANSPORT_STOP_ID ",typeof(string) ),new DataColumn("TRANSPORT_STOP_AMOUNT ",typeof(float ) ),new DataColumn("TRANSPORT_STOP_DATE ",typeof(string) ),
                    new DataColumn("TRANSPORT_DISCOUNT",typeof(string) ),new DataColumn("TRANSPORT_EXTRA_AMT ",typeof(string) ),new DataColumn("PAYABLE_TRANSPORT_AMOUNT",typeof(float ) ),new DataColumn("COUNTRY_ID",typeof(float ) ),
                    new DataColumn("COUNTRY_DESC",typeof(string) ),new DataColumn("PROVINCE_ID ",typeof(float ) ),new DataColumn("PROVINCE_DESC ",typeof(string) ),new DataColumn("CITY_DESC ",typeof(string) ),
                    new DataColumn("LOCATION_DESC ",typeof(string) ),new DataColumn("LEVEL_ID",typeof(float ) ),new DataColumn("LEVEL_NAME",typeof(string) ),new DataColumn("LEVEL_SHORT_NAME",typeof(string) ),
                    new DataColumn("CATEGORY_ID ",typeof(float ) ),new DataColumn("CATEGORY_NAME ",typeof(string) ),new DataColumn("CATEGORY_SHORT_NAME ",typeof(string) ),new DataColumn("GRP_ID",typeof(float ) ),
                    new DataColumn("GRP_NAME",typeof(string) ),new DataColumn("GRP_SHORT_NAME",typeof(string) ),new DataColumn("PROGRAM_ID_1",typeof(float ) ),new DataColumn("PROGRAM_NAME",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME",typeof(string) ),
                    new DataColumn("PROGRAM_TENURE",typeof(float ) ),new DataColumn("PROGRAM_LINE_ID ",typeof(float ) ),new DataColumn("PROGRAM_LINE_NAME ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME ",typeof(string) ),
                    new DataColumn("REFERENCE_ID",typeof(string) ),new DataColumn("REFERENCE_SOURCE",typeof(string) ),new DataColumn("CMP_REFERENCE ",typeof(string) ),new DataColumn("CMP_REFERENCE_DETAIL",typeof(string) ),
                    new DataColumn("PRODUCT_SALE_FLAG ",typeof(float ) ),new DataColumn("PRODUCT_ID",typeof(string) ),new DataColumn("PRODUCT_PRICE ",typeof(string) ),new DataColumn("MATURE_FLAG ",typeof(float ) ),
                    new DataColumn("MATURE_DATE ",typeof(string) ),new DataColumn("REMARKS ",typeof(string) ),new DataColumn("XQUALIFICATION",typeof(string) ),new DataColumn("XINSTITUTE_NAME ",typeof(string) ),
                    new DataColumn("XDEGREE_YEAR",typeof(string) ),new DataColumn("XROLLNO ",typeof(string) ),new DataColumn("XTOTAL_MARKS",typeof(string) ),new DataColumn("XOBTAINED_MARKS ",typeof(string) ),
                    new DataColumn("XGRADE_ID ",typeof(string) ),new DataColumn("XGRADE_DESC ",typeof(string) ),new DataColumn("ACADEMIC_PERIOD ",typeof(float ) ),new DataColumn("INSTALLMENT_FLAG_DateTime  ",typeof(DateTime )),
                    new DataColumn("INSTALLMENT_FLAG",typeof(float ) ),new DataColumn("FIRST_INS_PAID_FLAG_DateTime ",typeof(DateTime )),new DataColumn("FIRST_INS_PAID_FLAG ",typeof(float ) ),new DataColumn("INSTALLMENT_REVISE_FLAG ",typeof(float ) ),
                    new DataColumn("UCODE ",typeof(float ) ),new DataColumn("ENT_DATE",typeof(string) ),new DataColumn("LAST_UPDATE_BY",typeof(string) ),new DataColumn("LAST_UPDATE_DATE",typeof(string) ),
                    new DataColumn("ACTIVE_FLAG ",typeof(float ) ),new DataColumn("PROGRAM_ID_2",typeof(float ) ),new DataColumn("PROGRAM_NAME_1",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME_1",typeof(string) ),
                    new DataColumn("PROGRAM_TENURE_1",typeof(float ) ),new DataColumn("GRP_ID_1",typeof(float ) ),new DataColumn("UCODE_1 ",typeof(float ) ),new DataColumn("ENT_DATE_1",typeof(string) ),
                    new DataColumn("LAST_UPDATE_BY_1",typeof(string) ),new DataColumn("LAST_UPDATE_DATE_1",typeof(string) ),new DataColumn("ACTIVE_FLAG_1 ",typeof(float ) ),new DataColumn("PROGRAM_ID_3",typeof(float ) ),
                    new DataColumn("PROGRAM_LINE_ID_1 ",typeof(float ) ),new DataColumn("PROGRAM_LINE_NAME_1 ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME_1 ",typeof(string) ),new DataColumn("GENDER_ID ",typeof(float ) ),
                    new DataColumn("SHIFT_ID_1",typeof(float ) ),new DataColumn("UCODE_2 ",typeof(float ) ),new DataColumn("ENT_DATE_2",typeof(string) ),new DataColumn("LAST_UPDATE_BY_2",typeof(string) ),
                    new DataColumn("LAST_UPDATE_DATE_2",typeof(string) ),new DataColumn("ACTIVE_FLAG_2 ",typeof(float ) ),new DataColumn("ReferralInstitute ",typeof(string)),new DataColumn("ReferralPersonName",typeof(string)),
                    new DataColumn("ReferralCommission",typeof(decimal ) ),new DataColumn("MatricRollNumber",typeof(int ) ),new DataColumn("PresentAddressCityID",typeof(int ) ),new DataColumn("PresentAddressAreaID",typeof(int ) ),
                    new DataColumn("PRESENT_ADDRESS ",typeof(string) ),new DataColumn("PermanentAddressCityID",typeof(int ) ),new DataColumn("PermanentAddressAreaID",typeof(int ) ),new DataColumn("PERMANENT_ADDRESS ",typeof(string) ),
                    new DataColumn("BoardRegisterationNumber",typeof(string)),new DataColumn("SectionBatchID",typeof(long )),new DataColumn("Class_Title",typeof(string) ),new DataColumn("SectionBatchTitle ",typeof(string)),new DataColumn("RollNumber",typeof(string))
                }
                );

            if (!ModelState.IsValid)
            {
                return "ISSUE WITH THE PROVIDED DATA";
            }
            if (model.isFromInstitute == true)
            {
                if (model.AlumniStudentsList == null && model.CmpCode != null && model.SegCode != null)  //IF REGISTERING STUDENTS ALREADY PRESENT AS PASSOUT IN ALUMNI PORTAL
                {
                    using (Entities entitiess = new Entities())
                    {
                        model.AlumniStudentsList = entitiess.USERS_GET_ALUMNI_STUDENTS(model.CmpCode, model.SegCode).ToList<USERS_GET_ALUMNI_STUDENTS_Result>();
                    }
                }
                if (model.AlumniStudentsList != null && model.AlumniStudentsList.Count > 0)
                {
                    foreach (var alumniStudent in model.AlumniStudentsList)
                    {
                        string AspEmail = model.InstituteID.ToString() + alumniStudent.STUDENT_ID.ToString() + "@alumni.com";
                        var user = new ApplicationUser() { UserName = AspEmail, Email = AspEmail };
                        IdentityResult result = await UserManager.CreateAsync(user, "iuytrewq");  //Default Password
                        if (result.Succeeded)
                        {
                            UserDT.Rows.Add(
                                   user.Id, alumniStudent.StudentID, alumniStudent.FirstName, alumniStudent.LastName, alumniStudent.FirstName,
                                   alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
                                   alumniStudent.PresentAddressCityID, null, alumniStudent.PresentAddressAreaID, null, alumniStudent.PRESENT_ADDRESS,
                                   alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
                                   alumniStudent.PermanentAddressCityID, null, alumniStudent.PermanentAddressAreaID, null, alumniStudent.PERMANENT_ADDRESS,
                                   0, alumniStudent.SMS_MOBILE_NO, alumniStudent.FATHER_MOBILE_NO, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
                                   model.UserAddedBy);

                            AlumniDT.Rows.Add(
                                     alumniStudent.StudentID, alumniStudent.UserID, alumniStudent.FirstName, alumniStudent.LastName, alumniStudent.Surname, alumniStudent.DOB
                                     , alumniStudent.GenderID, alumniStudent.DisplayPicture, DateTime.Now/*model.SyncDate*/, alumniStudent.Status, alumniStudent.PROGRAM_ID, alumniStudent.TRNNO, alumniStudent.TRNDATE
                                     , alumniStudent.STUDENT_ID, alumniStudent.FORM_NO, alumniStudent.AYID, alumniStudent.AY_DESC, alumniStudent.CAMPAIGN_ID, alumniStudent.CAMPAIGN_NAME, alumniStudent.CAMPAIGN_SHORT_NAME
                                     , alumniStudent.CMPCODE, alumniStudent.CMPNAME, alumniStudent.CMP_SHORT_NAME, alumniStudent.SEGCODE, alumniStudent.SEGNAME, alumniStudent.SEG_SHORT_NAME, alumniStudent.ACCOUNT_NO
                                     , alumniStudent.FYID, alumniStudent.INQ_TYPE, alumniStudent.INQ_TYPE_DESC, alumniStudent.INQUIRY_TYPE, alumniStudent.INQUIRY_TYPE_DESC, alumniStudent.ADMISSION_TYPE, alumniStudent.ADMISSION_TYPE_DESC
                                     , alumniStudent.PRINCIPAL_VERIFY, alumniStudent.PRINCIPAL_VERIFY_DATE, alumniStudent.SHIFT_ID, alumniStudent.SHIFT_DESC, alumniStudent.PART, alumniStudent.PRE_FLAG, alumniStudent.PRE_FLAG_DATE
                                     , alumniStudent.PRE_FLAG_UCODE, alumniStudent.HEIGHT, alumniStudent.WAIST, alumniStudent.FirstName, alumniStudent.LAST_NAME, alumniStudent.FirstName, alumniStudent.DOB1, alumniStudent.GENDER
                                     , alumniStudent.GENDER_DESC, alumniStudent.FORMB_CNIC, alumniStudent.EMAIL_ADDRESS, alumniStudent.PIC_PATH, alumniStudent.MOBILE_NO, alumniStudent.LANDLINE_NO, alumniStudent.FATHER_NAME, alumniStudent.FATHER_MOBILE_NO
                                     , alumniStudent.FATHER_CNIC, alumniStudent.MOTHER_NAME, alumniStudent.MOTHER_MOBILE_NO, alumniStudent.MOTHER_CNIC, alumniStudent.GUARDIAN_NAME, alumniStudent.GUARDIAN_CNIC, alumniStudent.GUARDIAN_MOBILE_NO
                                     , alumniStudent.SMS_MOBILE_NO_TYPE, alumniStudent.SMS_MOBILE_NO_TYPE_DESC, alumniStudent.SMS_MOBILE_NO, alumniStudent.SMS_MOBILE_NO_CNIC, alumniStudent.KINSHIP_STUDENT_ID, alumniStudent.SIBLING_STUDENT_ID
                                     , alumniStudent.SECTION_ID, alumniStudent.SECTION_NAME, alumniStudent.SECTION_SHORT_NAME, alumniStudent.ROLL_NO, alumniStudent.FEE_ID, alumniStudent.ADMISSION_FEE, alumniStudent.MISC_FEE, alumniStudent.TUTION_FEE
                                     , alumniStudent.TOTAL_FEE, alumniStudent.ADMISSION_DISCOUNT, alumniStudent.MISC_DISCOUNT, alumniStudent.TUTION_DISCOUNT, alumniStudent.TOTAL_DISCOUNT, alumniStudent.PAYABLE_ADMISSION_FEE, alumniStudent.PAYABLE_MISC_FEE
                                     , alumniStudent.PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_ADMISSION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_MISC_FEE, alumniStudent.STRUCKOFF_FLAG, alumniStudent.STRUCKOFF_BY
                                     , alumniStudent.STRUCKOFF_DATE, alumniStudent.PROMOTE_FLAG, alumniStudent.PROMOTE_BY, alumniStudent.PROMOTE_DATE, alumniStudent.PASSOUT_FLAG, alumniStudent.PASSOUT_BY, alumniStudent.PASSOUT_DATE, alumniStudent.LEFT_FLAG
                                     , alumniStudent.LEFT_BY, alumniStudent.LEFT_DATE, alumniStudent.DROPOFF_FLAG, alumniStudent.DROPOFF_DATE, alumniStudent.DROPOFF_BY, alumniStudent.TRANSPORT_STOP_ID, alumniStudent.TRANSPORT_STOP_AMOUNT, alumniStudent.TRANSPORT_STOP_DATE
                                     , alumniStudent.TRANSPORT_DISCOUNT, alumniStudent.TRANSPORT_EXTRA_AMT, alumniStudent.PAYABLE_TRANSPORT_AMOUNT, alumniStudent.COUNTRY_ID, alumniStudent.COUNTRY_DESC, alumniStudent.PROVINCE_ID
                                     , alumniStudent.PROVINCE_DESC, alumniStudent.CITY_DESC, alumniStudent.LOCATION_DESC, alumniStudent.LEVEL_ID, alumniStudent.LEVEL_NAME, alumniStudent.LEVEL_SHORT_NAME, alumniStudent.CATEGORY_ID
                                     , alumniStudent.CATEGORY_NAME, alumniStudent.CATEGORY_SHORT_NAME, alumniStudent.GRP_ID, alumniStudent.GRP_NAME, alumniStudent.GRP_SHORT_NAME, alumniStudent.PROGRAM_ID_1, alumniStudent.PROGRAM_NAME, alumniStudent.PROGRAM_SHORT_NAME
                                     , alumniStudent.PROGRAM_TENURE, alumniStudent.PROGRAM_LINE_ID, alumniStudent.PROGRAM_LINE_NAME, alumniStudent.PROGRAM_LINE_SHORT_NAME, alumniStudent.REFERENCE_ID, alumniStudent.REFERENCE_SOURCE, alumniStudent.CMP_REFERENCE
                                     , alumniStudent.CMP_REFERENCE_DETAIL, alumniStudent.PRODUCT_SALE_FLAG, alumniStudent.PRODUCT_ID, alumniStudent.PRODUCT_PRICE, alumniStudent.MATURE_FLAG, alumniStudent.MATURE_DATE, alumniStudent.REMARKS
                                     , alumniStudent.XQUALIFICATION, alumniStudent.XINSTITUTE_NAME, alumniStudent.XDEGREE_YEAR, alumniStudent.XROLLNO, alumniStudent.XTOTAL_MARKS, alumniStudent.XOBTAINED_MARKS, alumniStudent.XGRADE_ID, alumniStudent.XGRADE_DESC
                                     , alumniStudent.ACADEMIC_PERIOD, alumniStudent.INSTALLMENT_FLAG_DATETIME, alumniStudent.INSTALLMENT_FLAG, alumniStudent.FIRST_INS_PAID_FLAG_DATETIME, alumniStudent.FIRST_INS_PAID_FLAG, alumniStudent.INSTALLMENT_REVISE_FLAG
                                     , alumniStudent.UCODE, alumniStudent.ENT_DATE, alumniStudent.LAST_UPDATE_BY, alumniStudent.LAST_UPDATE_DATE, alumniStudent.ACTIVE_FLAG, alumniStudent.PROGRAM_ID_2, alumniStudent.PROGRAM_NAME_1, alumniStudent.PROGRAM_SHORT_NAME_1
                                     , alumniStudent.PROGRAM_TENURE_1, alumniStudent.GRP_ID_1, alumniStudent.UCODE_1, alumniStudent.ENT_DATE_1, alumniStudent.LAST_UPDATE_BY_1, alumniStudent.LAST_UPDATE_DATE_1, alumniStudent.ACTIVE_FLAG_1
                                     , alumniStudent.PROGRAM_ID_3, alumniStudent.PROGRAM_LINE_ID_1, alumniStudent.PROGRAM_LINE_NAME_1, alumniStudent.PROGRAM_LINE_SHORT_NAME_1, alumniStudent.GENDER_ID, alumniStudent.SHIFT_ID_1
                                     , alumniStudent.UCODE_2, alumniStudent.ENT_DATE_2, alumniStudent.LAST_UPDATE_BY_2, alumniStudent.LAST_UPDATE_DATE_2, alumniStudent.ACTIVE_FLAG_2, alumniStudent.ReferralInstitute, alumniStudent.ReferralPersonName
                                     , alumniStudent.ReferralCommission, alumniStudent.MatricRollNumber, alumniStudent.PresentAddressCityID, alumniStudent.PresentAddressAreaID, alumniStudent.PRESENT_ADDRESS, alumniStudent.PermanentAddressCityID, alumniStudent.PermanentAddressAreaID
                                     , alumniStudent.PERMANENT_ADDRESS, alumniStudent.BoardRegisterationNumber, alumniStudent.SectionBatchID, alumniStudent.Class_Title, alumniStudent.SectionBatchTitle, alumniStudent.RollNumber
                                     );
                        }
                        else
                        {
                            ConstantHelper.EXCEPTION_LOG("AccountCreationAlumni", "In Account/RegisterBulkUsers/ DATA OF " + alumniStudent.FirstName + "(" + alumniStudent.STUDENT_ID + ")" + "IS NOT ADDED");
                        }
                    }
                }
            }
            else
            {
                var user = new ApplicationUser() { UserName = model.Email, Email = model.Email };
                IdentityResult result = await UserManager.CreateAsync(user, model.Password);
                if (!result.Succeeded)
                {
                    return "USER EMAIL/PASSWORD ISSUE";
                }
                model.presentAddressObj = model.presentAddressObj ?? new AccountUserHelper.PresentAddressObj();
                model.permanentAddressObj = model.permanentAddressObj ?? new AccountUserHelper.PermanentAddressObj();

                UserDT.Rows.Add(
                user.Id, null, model.FirstName, model.LastName, model.FirstName + " " + model.LastName,
                model.presentAddressObj.PresentAddressCountryID, model.presentAddressObj.PresentAddressCountryTitle, model.presentAddressObj.PresentAddressStateID, model.presentAddressObj.PresentAddressStateTitle,
                model.presentAddressObj.PresentAddressCityID, model.presentAddressObj.PresentAddressCityTitle, model.presentAddressObj.PresentAddressAreaID, model.presentAddressObj.PresentAddressAreaTitle, model.presentAddressObj.PresentStreetAddress,
                model.permanentAddressObj.PermanentAddressCountryID, model.permanentAddressObj.PermanentAddressCountryTitle, model.permanentAddressObj.PermanentAddressStateID, model.permanentAddressObj.PermanentAddressStateTitle,
                model.permanentAddressObj.PermanentAddressCityID, model.permanentAddressObj.PermanentAddressCityTitle, model.permanentAddressObj.PermanentAddressAreaID, model.permanentAddressObj.PermanentAddressAreaTitle, model.permanentAddressObj.PermanentStreetAddress,
                0, model.ContactNumber, model.ContactNumber2, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
                model.UserAddedBy);
            }

            var UserDetailsList = new SqlParameter("@UsersDetails", SqlDbType.Structured);
            UserDetailsList.TypeName = "dbo._USERS_";
            UserDetailsList.Value = UserDT;

            var AlumniUserDetailsList = new SqlParameter("@AlumniUserDetails", SqlDbType.Structured);
            AlumniUserDetailsList.TypeName = "dbo.ALUMNI_STUDENTS";
            AlumniUserDetailsList.Value = AlumniDT;

            using (Entities entities2 = new Entities())
            {
                string command = "";
                if (UserDT.Rows.Count > 0)
                {
                    command = "EXEC USERS_ADD_USER_BY_USER_TYPE_ID @UsersDetails";
                    entities2.Database.ExecuteSqlCommand(command, UserDetailsList);
                }

                if (AlumniDT.Rows.Count > 0)
                {
                    command = "EXEC USERS_ADD_ALUMNI_STUDENTS @AlumniUserDetails";
                    entities2.Database.ExecuteSqlCommand(command, AlumniUserDetailsList);
                }

            }
            UserDT.Clear();
            UserDT.Dispose();
            AlumniDT.Clear();
            AlumniDT.Dispose();
            return "ADDED SUCCESSFULLY";
        }


        [AllowAnonymous]
        [Route("RegisterBulkStudents")]
        public async Task<string> RegisterBulkStudents()
        {
            DataTable UserDT = new DataTable();
            DataTable AlumniDT = new DataTable();

            UserDT.Columns.AddRange(new DataColumn[]
                {
                    new DataColumn("AspNetUserID",typeof(string)),new DataColumn("StudentID",typeof(long)),new DataColumn("FirstName",typeof(string)),new DataColumn("LastName",typeof(string)),new DataColumn("FullName",typeof(string)),
                    new DataColumn("PresentAddressCountryID",typeof(int)),new DataColumn("PresentAddressCountryTitle",typeof(string)),
                    new DataColumn("PresentAddressStateID",typeof(int)),new DataColumn("PresentAddressStateTitle",typeof(string)),
                    new DataColumn("PresentAddressCityID",typeof(int)),new DataColumn("PresentAddressCityTitle",typeof(string)),
                    new DataColumn("PresentAddressAreaID",typeof(int)),new DataColumn("PresentAddressAreaTitle",typeof(string)),
                    new DataColumn("PresentStreetAddress",typeof(string)),
                    new DataColumn("PermanentAddressCountryID",typeof(int)),new DataColumn("PermanentAddressCountryTitle",typeof(string)),
                    new DataColumn("PermanentAddressStateID",typeof(int)),new DataColumn("PermanentAddressStateTitle",typeof(string)),
                    new DataColumn("PermanentAddressCityID",typeof(int)),new DataColumn("PermanentAddressCityTitle",typeof(string)),
                    new DataColumn("PermanentAddressAreaID",typeof(int)),new DataColumn("PermanentAddressAreaTitle",typeof(string)),
                    new DataColumn("PermanentStreetAddress",typeof(string)),
                    new DataColumn("ProfileCompletionPercentage",typeof(float)),new DataColumn("ContactNumber",typeof(string)),new DataColumn("ContactNumber2",typeof(string)),
                    new DataColumn("InstituteID",typeof(int)),new DataColumn("UserTypeID",typeof(int)),new DataColumn("UserTypeTitle",typeof(string)),new DataColumn("UserAddedBy",typeof(string))
                }
                );

            AlumniDT.Columns.AddRange(new DataColumn[]
                {
                    new DataColumn("StudentID",typeof(long )),new DataColumn("UserID",typeof(string)), new DataColumn("FirstName",typeof(string) ),new DataColumn("LastName",typeof(string)),new DataColumn("Surname ",typeof(string)),
                    new DataColumn("DOB" ,typeof(DateTime )),new DataColumn("GenderID",typeof(int )),new DataColumn("DisplayPicture",typeof(string)),new DataColumn("AddedDateTime ",typeof(DateTime )),new DataColumn("Status",typeof(bool ) ),
                    new DataColumn("PROGRAM_ID",typeof(float )),new DataColumn("TRNNO",typeof(float ) ),new DataColumn("TRNDATE ",typeof(string)),new DataColumn("STUDENT_ID",typeof(double)),/*replace*/
                    new DataColumn("FORM_NO ",typeof(string)),new DataColumn("AYID",typeof(float )),new DataColumn("AY_DESC ",typeof(string)),new DataColumn("CAMPAIGN_ID ",typeof(float )),new DataColumn("CAMPAIGN_NAME ",typeof(string) ),
                    new DataColumn("CAMPAIGN_SHORT_NAME ",typeof(string) ),new DataColumn("CMPCODE ",typeof(float )),new DataColumn("CMPNAME ",typeof(string)),new DataColumn("CMP_SHORT_NAME",typeof(string) ),
                    new DataColumn("SEGCODE ",typeof(float )),new DataColumn("SEGNAME ",typeof(string)),new DataColumn("SEG_SHORT_NAME",typeof(string) ),new DataColumn("ACCOUNT_NO",typeof(string) ),
                    new DataColumn("FYID",typeof(float )),new DataColumn("INQ_TYPE",typeof(float )),new DataColumn("INQ_TYPE_DESC ",typeof(string) ),new DataColumn("INQUIRY_TYPE",typeof(string) ),
                    new DataColumn("INQUIRY_TYPE_DESC ",typeof(string) ),new DataColumn("ADMISSION_TYPE",typeof(float )),new DataColumn("ADMISSION_TYPE_DESC ",typeof(string) ),new DataColumn("PRINCIPAL_VERIFY",typeof(float ) ),
                    new DataColumn("PRINCIPAL_VERIFY_DATE ",typeof(string) ),new DataColumn("SHIFT_ID",typeof(string)),new DataColumn("SHIFT_DESC",typeof(string)),new DataColumn("PART",typeof(float ) ),
                    new DataColumn("PRE_FLAG",typeof(float ) ),new DataColumn("PRE_FLAG_DATE ",typeof(string)),new DataColumn("PRE_FLAG_UCODE",typeof(string)),new DataColumn("HEIGHT",typeof(string) ),
                    new DataColumn("WAIST ",typeof(string) ),new DataColumn("FIRST_NAME",typeof(string)),new DataColumn("LAST_NAME ",typeof(string)),new DataColumn("FULL_NAME ",typeof(string)),
                    new DataColumn("DOB1",typeof(string)),new DataColumn("GENDER",typeof(string)),new DataColumn("GENDER_DESC ",typeof(string)),new DataColumn("FORMB_CNIC",typeof(string)),
                    new DataColumn("EMAIL_ADDRESS ",typeof(string)),new DataColumn("PIC_PATH",typeof(string)),new DataColumn("MOBILE_NO ",typeof(string)),new DataColumn("LANDLINE_NO ",typeof(string)),
                    new DataColumn("FATHER_NAME ",typeof(string)),new DataColumn("FATHER_MOBILE_NO",typeof(string)),new DataColumn("FATHER_CNIC ",typeof(string)),new DataColumn("MOTHER_NAME ",typeof(string)),new DataColumn("MOTHER_MOBILE_NO",typeof(string)),
                    new DataColumn("MOTHER_CNIC ",typeof(string)),new DataColumn("GUARDIAN_NAME ",typeof(string)),new DataColumn("GUARDIAN_CNIC ",typeof(string)),new DataColumn("GUARDIAN_MOBILE_NO",typeof(string)),
                    new DataColumn("SMS_MOBILE_NO_TYPE",typeof(string)),new DataColumn("SMS_MOBILE_NO_TYPE_DESC ",typeof(string)),new DataColumn("SMS_MOBILE_NO ",typeof(string)),new DataColumn("SMS_MOBILE_NO_CNIC",typeof(string)),
                    new DataColumn("KINSHIP_STUDENT_ID",typeof(string)),new DataColumn("SIBLING_STUDENT_ID",typeof(string)),new DataColumn("SECTION_ID",typeof(float ) ),new DataColumn("SECTION_NAME",typeof(string) ),
                    new DataColumn("SECTION_SHORT_NAME",typeof(string) ),new DataColumn("ROLL_NO ",typeof(float )),new DataColumn("FEE_ID",typeof(float )),new DataColumn("ADMISSION_FEE ",typeof(float )),
                    new DataColumn("MISC_FEE",typeof(float )),new DataColumn("TUTION_FEE",typeof(float )),new DataColumn("TOTAL_FEE ",typeof(float )),new DataColumn("ADMISSION_DISCOUNT",typeof(float )),
                    new DataColumn("MISC_DISCOUNT ",typeof(float )),new DataColumn("TUTION_DISCOUNT ",typeof(float )),new DataColumn("TOTAL_DISCOUNT",typeof(float )),new DataColumn("PAYABLE_ADMISSION_FEE ",typeof(float )),
                    new DataColumn("PAYABLE_MISC_FEE",typeof(float )),new DataColumn("PAYABLE_TUTION_FEE",typeof(float )),new DataColumn("TOTAL_PAYABLE_ADMISSION_FEE ",typeof(float )),new DataColumn("TOTAL_PAYABLE_TUTION_FEE",typeof(float )),
                    new DataColumn("TOTAL_PAYABLE_TUTION_MISC_FEE ",typeof(float )),new DataColumn("STRUCKOFF_FLAG",typeof(bool ) ),new DataColumn("STRUCKOFF_BY",typeof(string) ),new DataColumn("STRUCKOFF_DATE",typeof(string) ),
                    new DataColumn("PROMOTE_FLAG",typeof(bool ) ),new DataColumn("PROMOTE_BY",typeof(float ) ),new DataColumn("PROMOTE_DATE",typeof(string) ),new DataColumn("PASSOUT_FLAG",typeof(bool ) ),new DataColumn("PASSOUT_BY",typeof(string) ),
                    new DataColumn("PASSOUT_DATE",typeof(string) ),new DataColumn("LEFT_FLAG ",typeof(bool ) ),new DataColumn("LEFT_BY ",typeof(string) ),new DataColumn("LEFT_DATE ",typeof(string) ),new DataColumn("DROPOFF_FLAG",typeof(bool ) ),
                    new DataColumn("DROPOFF_DATE",typeof(string) ),new DataColumn("DROPOFF_BY",typeof(string) ),new DataColumn("TRANSPORT_STOP_ID ",typeof(string) ),new DataColumn("TRANSPORT_STOP_AMOUNT ",typeof(float ) ),new DataColumn("TRANSPORT_STOP_DATE ",typeof(string) ),
                    new DataColumn("TRANSPORT_DISCOUNT",typeof(string) ),new DataColumn("TRANSPORT_EXTRA_AMT ",typeof(string) ),new DataColumn("PAYABLE_TRANSPORT_AMOUNT",typeof(float ) ),new DataColumn("COUNTRY_ID",typeof(float ) ),
                    new DataColumn("COUNTRY_DESC",typeof(string) ),new DataColumn("PROVINCE_ID ",typeof(float ) ),new DataColumn("PROVINCE_DESC ",typeof(string) ),new DataColumn("CITY_DESC ",typeof(string) ),
                    new DataColumn("LOCATION_DESC ",typeof(string) ),new DataColumn("LEVEL_ID",typeof(float ) ),new DataColumn("LEVEL_NAME",typeof(string) ),new DataColumn("LEVEL_SHORT_NAME",typeof(string) ),
                    new DataColumn("CATEGORY_ID ",typeof(float ) ),new DataColumn("CATEGORY_NAME ",typeof(string) ),new DataColumn("CATEGORY_SHORT_NAME ",typeof(string) ),new DataColumn("GRP_ID",typeof(float ) ),
                    new DataColumn("GRP_NAME",typeof(string) ),new DataColumn("GRP_SHORT_NAME",typeof(string) ),new DataColumn("PROGRAM_ID_1",typeof(float ) ),new DataColumn("PROGRAM_NAME",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME",typeof(string) ),
                    new DataColumn("PROGRAM_TENURE",typeof(float ) ),new DataColumn("PROGRAM_LINE_ID ",typeof(float ) ),new DataColumn("PROGRAM_LINE_NAME ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME ",typeof(string) ),
                    new DataColumn("REFERENCE_ID",typeof(string) ),new DataColumn("REFERENCE_SOURCE",typeof(string) ),new DataColumn("CMP_REFERENCE ",typeof(string) ),new DataColumn("CMP_REFERENCE_DETAIL",typeof(string) ),
                    new DataColumn("PRODUCT_SALE_FLAG ",typeof(float ) ),new DataColumn("PRODUCT_ID",typeof(string) ),new DataColumn("PRODUCT_PRICE ",typeof(string) ),new DataColumn("MATURE_FLAG ",typeof(float ) ),
                    new DataColumn("MATURE_DATE ",typeof(string) ),new DataColumn("REMARKS ",typeof(string) ),new DataColumn("XQUALIFICATION",typeof(string) ),new DataColumn("XINSTITUTE_NAME ",typeof(string) ),
                    new DataColumn("XDEGREE_YEAR",typeof(string) ),new DataColumn("XROLLNO ",typeof(string) ),new DataColumn("XTOTAL_MARKS",typeof(string) ),new DataColumn("XOBTAINED_MARKS ",typeof(string) ),
                    new DataColumn("XGRADE_ID ",typeof(string) ),new DataColumn("XGRADE_DESC ",typeof(string) ),new DataColumn("ACADEMIC_PERIOD ",typeof(float ) ),new DataColumn("INSTALLMENT_FLAG_DateTime  ",typeof(DateTime )),
                    new DataColumn("INSTALLMENT_FLAG",typeof(float ) ),new DataColumn("FIRST_INS_PAID_FLAG_DateTime ",typeof(DateTime )),new DataColumn("FIRST_INS_PAID_FLAG ",typeof(float ) ),new DataColumn("INSTALLMENT_REVISE_FLAG ",typeof(float ) ),
                    new DataColumn("UCODE ",typeof(float ) ),new DataColumn("ENT_DATE",typeof(string) ),new DataColumn("LAST_UPDATE_BY",typeof(string) ),new DataColumn("LAST_UPDATE_DATE",typeof(string) ),
                    new DataColumn("ACTIVE_FLAG ",typeof(float ) ),new DataColumn("PROGRAM_ID_2",typeof(float ) ),new DataColumn("PROGRAM_NAME_1",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME_1",typeof(string) ),
                    new DataColumn("PROGRAM_TENURE_1",typeof(float ) ),new DataColumn("GRP_ID_1",typeof(float ) ),new DataColumn("UCODE_1 ",typeof(float ) ),new DataColumn("ENT_DATE_1",typeof(string) ),
                    new DataColumn("LAST_UPDATE_BY_1",typeof(string) ),new DataColumn("LAST_UPDATE_DATE_1",typeof(string) ),new DataColumn("ACTIVE_FLAG_1 ",typeof(float ) ),new DataColumn("PROGRAM_ID_3",typeof(float ) ),
                    new DataColumn("PROGRAM_LINE_ID_1 ",typeof(float ) ),new DataColumn("PROGRAM_LINE_NAME_1 ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME_1 ",typeof(string) ),new DataColumn("GENDER_ID ",typeof(float ) ),
                    new DataColumn("SHIFT_ID_1",typeof(float ) ),new DataColumn("UCODE_2 ",typeof(float ) ),new DataColumn("ENT_DATE_2",typeof(string) ),new DataColumn("LAST_UPDATE_BY_2",typeof(string) ),
                    new DataColumn("LAST_UPDATE_DATE_2",typeof(string) ),new DataColumn("ACTIVE_FLAG_2 ",typeof(float ) ),new DataColumn("ReferralInstitute ",typeof(string)),new DataColumn("ReferralPersonName",typeof(string)),
                    new DataColumn("ReferralCommission",typeof(decimal ) ),new DataColumn("MatricRollNumber",typeof(int ) ),new DataColumn("PresentAddressCityID",typeof(int ) ),new DataColumn("PresentAddressAreaID",typeof(int ) ),
                    new DataColumn("PRESENT_ADDRESS ",typeof(string) ),new DataColumn("PermanentAddressCityID",typeof(int ) ),new DataColumn("PermanentAddressAreaID",typeof(int ) ),new DataColumn("PERMANENT_ADDRESS ",typeof(string) ),
                    new DataColumn("BoardRegisterationNumber",typeof(string)),new DataColumn("SectionBatchID",typeof(long )),new DataColumn("Class_Title",typeof(string) ),new DataColumn("SectionBatchTitle ",typeof(string)),new DataColumn("RollNumber",typeof(string))
                }
                );

            if (!ModelState.IsValid)
            {
                return "ISSUE WITH THE PROVIDED DATA";
            }

            var AlumniStudentsList = new List<USERS_GET_ALUMNI_STUDENTS_Result>();
                using (Entities entitiess = new Entities())
                {
                     AlumniStudentsList = entitiess.USERS_GET_ALUMNI_STUDENTS(null, null).ToList<USERS_GET_ALUMNI_STUDENTS_Result>();
                }

            if (AlumniStudentsList != null && AlumniStudentsList.Count > 0)
            {
                foreach (var alumniStudent in AlumniStudentsList)
                {
                    string AspEmail = "1" + alumniStudent.STUDENT_ID.ToString() + "@alumni.com";
                    var user = new ApplicationUser() { UserName = AspEmail, Email = AspEmail };
                    IdentityResult result = await UserManager.CreateAsync(user, "iuytrewq");  //Default Password
                    if (result.Succeeded)
                    {
                        UserDT.Rows.Add(
                               user.Id, alumniStudent.StudentID, alumniStudent.FirstName, alumniStudent.LastName, alumniStudent.FirstName,
                               alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
                               alumniStudent.PresentAddressCityID, null, alumniStudent.PresentAddressAreaID, null, alumniStudent.PRESENT_ADDRESS,
                               alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
                               alumniStudent.PermanentAddressCityID, null, alumniStudent.PermanentAddressAreaID, null, alumniStudent.PERMANENT_ADDRESS,
                               0, alumniStudent.SMS_MOBILE_NO, alumniStudent.FATHER_MOBILE_NO, 1, 2, "Alumni",
                               "By Bulk API Call");

                        AlumniDT.Rows.Add(
                                 alumniStudent.StudentID, alumniStudent.UserID, alumniStudent.FirstName, alumniStudent.LastName, alumniStudent.Surname, alumniStudent.DOB
                                 , alumniStudent.GenderID, alumniStudent.DisplayPicture, DateTime.Now/*model.SyncDate*/, alumniStudent.Status, alumniStudent.PROGRAM_ID, alumniStudent.TRNNO, alumniStudent.TRNDATE
                                 , alumniStudent.STUDENT_ID, alumniStudent.FORM_NO, alumniStudent.AYID, alumniStudent.AY_DESC, alumniStudent.CAMPAIGN_ID, alumniStudent.CAMPAIGN_NAME, alumniStudent.CAMPAIGN_SHORT_NAME
                                 , alumniStudent.CMPCODE, alumniStudent.CMPNAME, alumniStudent.CMP_SHORT_NAME, alumniStudent.SEGCODE, alumniStudent.SEGNAME, alumniStudent.SEG_SHORT_NAME, alumniStudent.ACCOUNT_NO
                                 , alumniStudent.FYID, alumniStudent.INQ_TYPE, alumniStudent.INQ_TYPE_DESC, alumniStudent.INQUIRY_TYPE, alumniStudent.INQUIRY_TYPE_DESC, alumniStudent.ADMISSION_TYPE, alumniStudent.ADMISSION_TYPE_DESC
                                 , alumniStudent.PRINCIPAL_VERIFY, alumniStudent.PRINCIPAL_VERIFY_DATE, alumniStudent.SHIFT_ID, alumniStudent.SHIFT_DESC, alumniStudent.PART, alumniStudent.PRE_FLAG, alumniStudent.PRE_FLAG_DATE
                                 , alumniStudent.PRE_FLAG_UCODE, alumniStudent.HEIGHT, alumniStudent.WAIST, alumniStudent.FirstName, alumniStudent.LAST_NAME, alumniStudent.FirstName, alumniStudent.DOB1, alumniStudent.GENDER
                                 , alumniStudent.GENDER_DESC, alumniStudent.FORMB_CNIC, alumniStudent.EMAIL_ADDRESS, alumniStudent.PIC_PATH, alumniStudent.MOBILE_NO, alumniStudent.LANDLINE_NO, alumniStudent.FATHER_NAME, alumniStudent.FATHER_MOBILE_NO
                                 , alumniStudent.FATHER_CNIC, alumniStudent.MOTHER_NAME, alumniStudent.MOTHER_MOBILE_NO, alumniStudent.MOTHER_CNIC, alumniStudent.GUARDIAN_NAME, alumniStudent.GUARDIAN_CNIC, alumniStudent.GUARDIAN_MOBILE_NO
                                 , alumniStudent.SMS_MOBILE_NO_TYPE, alumniStudent.SMS_MOBILE_NO_TYPE_DESC, alumniStudent.SMS_MOBILE_NO, alumniStudent.SMS_MOBILE_NO_CNIC, alumniStudent.KINSHIP_STUDENT_ID, alumniStudent.SIBLING_STUDENT_ID
                                 , alumniStudent.SECTION_ID, alumniStudent.SECTION_NAME, alumniStudent.SECTION_SHORT_NAME, alumniStudent.ROLL_NO, alumniStudent.FEE_ID, alumniStudent.ADMISSION_FEE, alumniStudent.MISC_FEE, alumniStudent.TUTION_FEE
                                 , alumniStudent.TOTAL_FEE, alumniStudent.ADMISSION_DISCOUNT, alumniStudent.MISC_DISCOUNT, alumniStudent.TUTION_DISCOUNT, alumniStudent.TOTAL_DISCOUNT, alumniStudent.PAYABLE_ADMISSION_FEE, alumniStudent.PAYABLE_MISC_FEE
                                 , alumniStudent.PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_ADMISSION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_MISC_FEE, alumniStudent.STRUCKOFF_FLAG, alumniStudent.STRUCKOFF_BY
                                 , alumniStudent.STRUCKOFF_DATE, alumniStudent.PROMOTE_FLAG, alumniStudent.PROMOTE_BY, alumniStudent.PROMOTE_DATE, alumniStudent.PASSOUT_FLAG, alumniStudent.PASSOUT_BY, alumniStudent.PASSOUT_DATE, alumniStudent.LEFT_FLAG
                                 , alumniStudent.LEFT_BY, alumniStudent.LEFT_DATE, alumniStudent.DROPOFF_FLAG, alumniStudent.DROPOFF_DATE, alumniStudent.DROPOFF_BY, alumniStudent.TRANSPORT_STOP_ID, alumniStudent.TRANSPORT_STOP_AMOUNT, alumniStudent.TRANSPORT_STOP_DATE
                                 , alumniStudent.TRANSPORT_DISCOUNT, alumniStudent.TRANSPORT_EXTRA_AMT, alumniStudent.PAYABLE_TRANSPORT_AMOUNT, alumniStudent.COUNTRY_ID, alumniStudent.COUNTRY_DESC, alumniStudent.PROVINCE_ID
                                 , alumniStudent.PROVINCE_DESC, alumniStudent.CITY_DESC, alumniStudent.LOCATION_DESC, alumniStudent.LEVEL_ID, alumniStudent.LEVEL_NAME, alumniStudent.LEVEL_SHORT_NAME, alumniStudent.CATEGORY_ID
                                 , alumniStudent.CATEGORY_NAME, alumniStudent.CATEGORY_SHORT_NAME, alumniStudent.GRP_ID, alumniStudent.GRP_NAME, alumniStudent.GRP_SHORT_NAME, alumniStudent.PROGRAM_ID_1, alumniStudent.PROGRAM_NAME, alumniStudent.PROGRAM_SHORT_NAME
                                 , alumniStudent.PROGRAM_TENURE, alumniStudent.PROGRAM_LINE_ID, alumniStudent.PROGRAM_LINE_NAME, alumniStudent.PROGRAM_LINE_SHORT_NAME, alumniStudent.REFERENCE_ID, alumniStudent.REFERENCE_SOURCE, alumniStudent.CMP_REFERENCE
                                 , alumniStudent.CMP_REFERENCE_DETAIL, alumniStudent.PRODUCT_SALE_FLAG, alumniStudent.PRODUCT_ID, alumniStudent.PRODUCT_PRICE, alumniStudent.MATURE_FLAG, alumniStudent.MATURE_DATE, alumniStudent.REMARKS
                                 , alumniStudent.XQUALIFICATION, alumniStudent.XINSTITUTE_NAME, alumniStudent.XDEGREE_YEAR, alumniStudent.XROLLNO, alumniStudent.XTOTAL_MARKS, alumniStudent.XOBTAINED_MARKS, alumniStudent.XGRADE_ID, alumniStudent.XGRADE_DESC
                                 , alumniStudent.ACADEMIC_PERIOD, alumniStudent.INSTALLMENT_FLAG_DATETIME, alumniStudent.INSTALLMENT_FLAG, alumniStudent.FIRST_INS_PAID_FLAG_DATETIME, alumniStudent.FIRST_INS_PAID_FLAG, alumniStudent.INSTALLMENT_REVISE_FLAG
                                 , alumniStudent.UCODE, alumniStudent.ENT_DATE, alumniStudent.LAST_UPDATE_BY, alumniStudent.LAST_UPDATE_DATE, alumniStudent.ACTIVE_FLAG, alumniStudent.PROGRAM_ID_2, alumniStudent.PROGRAM_NAME_1, alumniStudent.PROGRAM_SHORT_NAME_1
                                 , alumniStudent.PROGRAM_TENURE_1, alumniStudent.GRP_ID_1, alumniStudent.UCODE_1, alumniStudent.ENT_DATE_1, alumniStudent.LAST_UPDATE_BY_1, alumniStudent.LAST_UPDATE_DATE_1, alumniStudent.ACTIVE_FLAG_1
                                 , alumniStudent.PROGRAM_ID_3, alumniStudent.PROGRAM_LINE_ID_1, alumniStudent.PROGRAM_LINE_NAME_1, alumniStudent.PROGRAM_LINE_SHORT_NAME_1, alumniStudent.GENDER_ID, alumniStudent.SHIFT_ID_1
                                 , alumniStudent.UCODE_2, alumniStudent.ENT_DATE_2, alumniStudent.LAST_UPDATE_BY_2, alumniStudent.LAST_UPDATE_DATE_2, alumniStudent.ACTIVE_FLAG_2, alumniStudent.ReferralInstitute, alumniStudent.ReferralPersonName
                                 , alumniStudent.ReferralCommission, alumniStudent.MatricRollNumber, alumniStudent.PresentAddressCityID, alumniStudent.PresentAddressAreaID, alumniStudent.PRESENT_ADDRESS, alumniStudent.PermanentAddressCityID, alumniStudent.PermanentAddressAreaID
                                 , alumniStudent.PERMANENT_ADDRESS, alumniStudent.BoardRegisterationNumber, alumniStudent.SectionBatchID, alumniStudent.Class_Title, alumniStudent.SectionBatchTitle, alumniStudent.RollNumber
                                 );
                    }
                    else
                    {
                        ConstantHelper.EXCEPTION_LOG("AccountCreationAlumni", "In Account/RegisterBulkUsers/ DATA OF " + alumniStudent.FirstName + "(" + alumniStudent.STUDENT_ID + ")" + "IS NOT ADDED");
                    }
                }
            }

            var UserDetailsList = new SqlParameter("@UsersDetails", SqlDbType.Structured);
            UserDetailsList.TypeName = "dbo._USERS_";
            UserDetailsList.Value = UserDT;

            var AlumniUserDetailsList = new SqlParameter("@AlumniUserDetails", SqlDbType.Structured);
            AlumniUserDetailsList.TypeName = "dbo.ALUMNI_STUDENTS";
            AlumniUserDetailsList.Value = AlumniDT;

            using (Entities entities2 = new Entities())
            {
                string command = "";
                if (UserDT.Rows.Count > 0)
                {
                    command = "EXEC USERS_ADD_USER_BY_USER_TYPE_ID @UsersDetails";
                    entities2.Database.ExecuteSqlCommand(command, UserDetailsList);
                }

                if (AlumniDT.Rows.Count > 0)
                {
                    command = "EXEC USERS_ADD_ALUMNI_STUDENTS @AlumniUserDetails";
                    entities2.Database.ExecuteSqlCommand(command, AlumniUserDetailsList);
                }

            }
            UserDT.Clear();
            UserDT.Dispose();
            AlumniDT.Clear();
            AlumniDT.Dispose();
            return "ADDED SUCCESSFULLY";
        }

        //POST api/Account/RegisterExternal
        [OverrideAuthentication]
        [HostAuthentication(DefaultAuthenticationTypes.ExternalBearer)]
        [Route("RegisterExternal")]
        public async Task<IHttpActionResult> RegisterExternal(RegisterExternalBindingModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var info = await Authentication.GetExternalLoginInfoAsync();
            if (info == null)
            {
                return InternalServerError();
            }

            var user = new ApplicationUser() { UserName = model.Email, Email = model.Email };

            IdentityResult result = await UserManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                return GetErrorResult(result);
            }

            result = await UserManager.AddLoginAsync(user.Id, info.Login);
            if (!result.Succeeded)
            {
                return GetErrorResult(result);
            }
            return Ok();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _userManager != null)
            {
                _userManager.Dispose();
                _userManager = null;
            }

            base.Dispose(disposing);
        }

        #region Helpers

        private IAuthenticationManager Authentication
        {
            get { return Request.GetOwinContext().Authentication; }
        }

        private IHttpActionResult GetErrorResult(IdentityResult result)
        {
            if (result == null)
            {
                return InternalServerError();
            }

            if (!result.Succeeded)
            {
                if (result.Errors != null)
                {
                    foreach (string error in result.Errors)
                    {
                        ModelState.AddModelError("", error);
                    }
                }

                if (ModelState.IsValid)
                {
                    // No ModelState errors are available to send, so just return an empty BadRequest.
                    return BadRequest();
                }

                return BadRequest(ModelState);
            }

            return null;
        }

        private class ExternalLoginData
        {
            public string LoginProvider { get; set; }
            public string ProviderKey { get; set; }
            public string UserName { get; set; }

            public IList<Claim> GetClaims()
            {
                IList<Claim> claims = new List<Claim>();
                claims.Add(new Claim(ClaimTypes.NameIdentifier, ProviderKey, null, LoginProvider));

                if (UserName != null)
                {
                    claims.Add(new Claim(ClaimTypes.Name, UserName, null, LoginProvider));
                }

                return claims;
            }

            public static ExternalLoginData FromIdentity(ClaimsIdentity identity)
            {
                if (identity == null)
                {
                    return null;
                }

                Claim providerKeyClaim = identity.FindFirst(ClaimTypes.NameIdentifier);

                if (providerKeyClaim == null || String.IsNullOrEmpty(providerKeyClaim.Issuer)
                    || String.IsNullOrEmpty(providerKeyClaim.Value))
                {
                    return null;
                }

                if (providerKeyClaim.Issuer == ClaimsIdentity.DefaultIssuer)
                {
                    return null;
                }

                return new ExternalLoginData
                {
                    LoginProvider = providerKeyClaim.Issuer,
                    ProviderKey = providerKeyClaim.Value,
                    UserName = identity.FindFirstValue(ClaimTypes.Name)
                };
            }
        }

        private static class RandomOAuthStateGenerator
        {
            private static RandomNumberGenerator _random = new RNGCryptoServiceProvider();

            public static string Generate(int strengthInBits)
            {
                const int bitsPerByte = 8;

                if (strengthInBits % bitsPerByte != 0)
                {
                    throw new ArgumentException("strengthInBits must be evenly divisible by 8.", "strengthInBits");
                }

                int strengthInBytes = strengthInBits / bitsPerByte;

                byte[] data = new byte[strengthInBytes];
                _random.GetBytes(data);
                return HttpServerUtility.UrlTokenEncode(data);
            }
        }

        #endregion
    }
}

#region REGISTER_OBJECT_WALI_API (VALID)
//// POST api/Account/RegisterBulkUsers
//[AllowAnonymous]
//[Route("RegisterBulkUsers")]
//public async Task<string> RegisterBulkUsers(AccountUserHelper.UserProfileHelperForAlumni model)
//{
//    DataTable UserDT = new DataTable();
//    DataTable AlumniDT = new DataTable();

//    UserDT.Columns.AddRange(new DataColumn[]
//        {
//                    new DataColumn("AspNetUserID",typeof(string)),new DataColumn("StudentID",typeof(long)),new DataColumn("FirstName",typeof(string)),new DataColumn("LastName",typeof(string)),new DataColumn("FullName",typeof(string)),
//                    new DataColumn("PresentAddressCountryID",typeof(int)),new DataColumn("PresentAddressCountryTitle",typeof(string)),
//                    new DataColumn("PresentAddressStateID",typeof(int)),new DataColumn("PresentAddressStateTitle",typeof(string)),
//                    new DataColumn("PresentAddressCityID",typeof(int)),new DataColumn("PresentAddressCityTitle",typeof(string)),
//                    new DataColumn("PresentAddressAreaID",typeof(int)),new DataColumn("PresentAddressAreaTitle",typeof(string)),
//                    new DataColumn("PresentStreetAddress",typeof(string)),
//                    new DataColumn("PermanentAddressCountryID",typeof(int)),new DataColumn("PermanentAddressCountryTitle",typeof(string)),
//                    new DataColumn("PermanentAddressStateID",typeof(int)),new DataColumn("PermanentAddressStateTitle",typeof(string)),
//                    new DataColumn("PermanentAddressCityID",typeof(int)),new DataColumn("PermanentAddressCityTitle",typeof(string)),
//                    new DataColumn("PermanentAddressAreaID",typeof(int)),new DataColumn("PermanentAddressAreaTitle",typeof(string)),
//                    new DataColumn("PermanentStreetAddress",typeof(string)),
//                    new DataColumn("ProfileCompletionPercentage",typeof(float)),new DataColumn("ContactNumber",typeof(string)),new DataColumn("ContactNumber2",typeof(string)),
//                    new DataColumn("InstituteID",typeof(int)),new DataColumn("UserTypeID",typeof(int)),new DataColumn("UserTypeTitle",typeof(string)),new DataColumn("UserAddedBy",typeof(string))
//        }
//        );

//    AlumniDT.Columns.AddRange(new DataColumn[]
//        {
//                    new DataColumn("StudentID",typeof(long )),new DataColumn("UserID",typeof(string)), new DataColumn("FirstName",typeof(string) ),new DataColumn("LastName",typeof(string)),new DataColumn("Surname ",typeof(string)),
//                    new DataColumn("DOB" ,typeof(DateTime )),new DataColumn("GenderID",typeof(int )),new DataColumn("DisplayPicture",typeof(string)),new DataColumn("AddedDateTime ",typeof(DateTime )),new DataColumn("Status",typeof(bool ) ),
//                    new DataColumn("PROGRAM_ID",typeof(float )),new DataColumn("TRNNO",typeof(float ) ),new DataColumn("TRNDATE ",typeof(string)),new DataColumn("STUDENT_ID",typeof(double)),/*replace*/
//                    new DataColumn("FORM_NO ",typeof(string)),new DataColumn("AYID",typeof(float )),new DataColumn("AY_DESC ",typeof(string)),new DataColumn("CAMPAIGN_ID ",typeof(float )),new DataColumn("CAMPAIGN_NAME ",typeof(string) ),
//                    new DataColumn("CAMPAIGN_SHORT_NAME ",typeof(string) ),new DataColumn("CMPCODE ",typeof(float )),new DataColumn("CMPNAME ",typeof(string)),new DataColumn("CMP_SHORT_NAME",typeof(string) ),
//                    new DataColumn("SEGCODE ",typeof(float )),new DataColumn("SEGNAME ",typeof(string)),new DataColumn("SEG_SHORT_NAME",typeof(string) ),new DataColumn("ACCOUNT_NO",typeof(string) ),
//                    new DataColumn("FYID",typeof(float )),new DataColumn("INQ_TYPE",typeof(float )),new DataColumn("INQ_TYPE_DESC ",typeof(string) ),new DataColumn("INQUIRY_TYPE",typeof(string) ),
//                    new DataColumn("INQUIRY_TYPE_DESC ",typeof(string) ),new DataColumn("ADMISSION_TYPE",typeof(float )),new DataColumn("ADMISSION_TYPE_DESC ",typeof(string) ),new DataColumn("PRINCIPAL_VERIFY",typeof(float ) ),
//                    new DataColumn("PRINCIPAL_VERIFY_DATE ",typeof(string) ),new DataColumn("SHIFT_ID",typeof(string)),new DataColumn("SHIFT_DESC",typeof(string)),new DataColumn("PART",typeof(float ) ),
//                    new DataColumn("PRE_FLAG",typeof(float ) ),new DataColumn("PRE_FLAG_DATE ",typeof(string)),new DataColumn("PRE_FLAG_UCODE",typeof(string)),new DataColumn("HEIGHT",typeof(string) ),
//                    new DataColumn("WAIST ",typeof(string) ),new DataColumn("FIRST_NAME",typeof(string)),new DataColumn("LAST_NAME ",typeof(string)),new DataColumn("FULL_NAME ",typeof(string)),
//                    new DataColumn("DOB1",typeof(string)),new DataColumn("GENDER",typeof(string)),new DataColumn("GENDER_DESC ",typeof(string)),new DataColumn("FORMB_CNIC",typeof(string)),
//                    new DataColumn("EMAIL_ADDRESS ",typeof(string)),new DataColumn("PIC_PATH",typeof(string)),new DataColumn("MOBILE_NO ",typeof(string)),new DataColumn("LANDLINE_NO ",typeof(string)),
//                    new DataColumn("FATHER_NAME ",typeof(string)),new DataColumn("FATHER_MOBILE_NO",typeof(string)),new DataColumn("FATHER_CNIC ",typeof(string)),new DataColumn("MOTHER_NAME ",typeof(string)),new DataColumn("MOTHER_MOBILE_NO",typeof(string)),
//                    new DataColumn("MOTHER_CNIC ",typeof(string)),new DataColumn("GUARDIAN_NAME ",typeof(string)),new DataColumn("GUARDIAN_CNIC ",typeof(string)),new DataColumn("GUARDIAN_MOBILE_NO",typeof(string)),
//                    new DataColumn("SMS_MOBILE_NO_TYPE",typeof(string)),new DataColumn("SMS_MOBILE_NO_TYPE_DESC ",typeof(string)),new DataColumn("SMS_MOBILE_NO ",typeof(string)),new DataColumn("SMS_MOBILE_NO_CNIC",typeof(string)),
//                    new DataColumn("KINSHIP_STUDENT_ID",typeof(string)),new DataColumn("SIBLING_STUDENT_ID",typeof(string)),new DataColumn("SECTION_ID",typeof(float ) ),new DataColumn("SECTION_NAME",typeof(string) ),
//                    new DataColumn("SECTION_SHORT_NAME",typeof(string) ),new DataColumn("ROLL_NO ",typeof(float )),new DataColumn("FEE_ID",typeof(float )),new DataColumn("ADMISSION_FEE ",typeof(float )),
//                    new DataColumn("MISC_FEE",typeof(float )),new DataColumn("TUTION_FEE",typeof(float )),new DataColumn("TOTAL_FEE ",typeof(float )),new DataColumn("ADMISSION_DISCOUNT",typeof(float )),
//                    new DataColumn("MISC_DISCOUNT ",typeof(float )),new DataColumn("TUTION_DISCOUNT ",typeof(float )),new DataColumn("TOTAL_DISCOUNT",typeof(float )),new DataColumn("PAYABLE_ADMISSION_FEE ",typeof(float )),
//                    new DataColumn("PAYABLE_MISC_FEE",typeof(float )),new DataColumn("PAYABLE_TUTION_FEE",typeof(float )),new DataColumn("TOTAL_PAYABLE_ADMISSION_FEE ",typeof(float )),new DataColumn("TOTAL_PAYABLE_TUTION_FEE",typeof(float )),
//                    new DataColumn("TOTAL_PAYABLE_TUTION_MISC_FEE ",typeof(float )),new DataColumn("STRUCKOFF_FLAG",typeof(bool ) ),new DataColumn("STRUCKOFF_BY",typeof(string) ),new DataColumn("STRUCKOFF_DATE",typeof(string) ),
//                    new DataColumn("PROMOTE_FLAG",typeof(bool ) ),new DataColumn("PROMOTE_BY",typeof(float ) ),new DataColumn("PROMOTE_DATE",typeof(string) ),new DataColumn("PASSOUT_FLAG",typeof(bool ) ),new DataColumn("PASSOUT_BY",typeof(string) ),
//                    new DataColumn("PASSOUT_DATE",typeof(string) ),new DataColumn("LEFT_FLAG ",typeof(bool ) ),new DataColumn("LEFT_BY ",typeof(string) ),new DataColumn("LEFT_DATE ",typeof(string) ),new DataColumn("DROPOFF_FLAG",typeof(bool ) ),
//                    new DataColumn("DROPOFF_DATE",typeof(string) ),new DataColumn("DROPOFF_BY",typeof(string) ),new DataColumn("TRANSPORT_STOP_ID ",typeof(string) ),new DataColumn("TRANSPORT_STOP_AMOUNT ",typeof(float ) ),new DataColumn("TRANSPORT_STOP_DATE ",typeof(string) ),
//                    new DataColumn("TRANSPORT_DISCOUNT",typeof(string) ),new DataColumn("TRANSPORT_EXTRA_AMT ",typeof(string) ),new DataColumn("PAYABLE_TRANSPORT_AMOUNT",typeof(float ) ),new DataColumn("COUNTRY_ID",typeof(float ) ),
//                    new DataColumn("COUNTRY_DESC",typeof(string) ),new DataColumn("PROVINCE_ID ",typeof(float ) ),new DataColumn("PROVINCE_DESC ",typeof(string) ),new DataColumn("CITY_DESC ",typeof(string) ),
//                    new DataColumn("LOCATION_DESC ",typeof(string) ),new DataColumn("LEVEL_ID",typeof(float ) ),new DataColumn("LEVEL_NAME",typeof(string) ),new DataColumn("LEVEL_SHORT_NAME",typeof(string) ),
//                    new DataColumn("CATEGORY_ID ",typeof(float ) ),new DataColumn("CATEGORY_NAME ",typeof(string) ),new DataColumn("CATEGORY_SHORT_NAME ",typeof(string) ),new DataColumn("GRP_ID",typeof(float ) ),
//                    new DataColumn("GRP_NAME",typeof(string) ),new DataColumn("GRP_SHORT_NAME",typeof(string) ),new DataColumn("PROGRAM_ID_1",typeof(float ) ),new DataColumn("PROGRAM_NAME",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME",typeof(string) ),
//                    new DataColumn("PROGRAM_TENURE",typeof(float ) ),new DataColumn("PROGRAM_LINE_ID ",typeof(float ) ),new DataColumn("PROGRAM_LINE_NAME ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME ",typeof(string) ),
//                    new DataColumn("REFERENCE_ID",typeof(string) ),new DataColumn("REFERENCE_SOURCE",typeof(string) ),new DataColumn("CMP_REFERENCE ",typeof(string) ),new DataColumn("CMP_REFERENCE_DETAIL",typeof(string) ),
//                    new DataColumn("PRODUCT_SALE_FLAG ",typeof(float ) ),new DataColumn("PRODUCT_ID",typeof(string) ),new DataColumn("PRODUCT_PRICE ",typeof(string) ),new DataColumn("MATURE_FLAG ",typeof(float ) ),
//                    new DataColumn("MATURE_DATE ",typeof(string) ),new DataColumn("REMARKS ",typeof(string) ),new DataColumn("XQUALIFICATION",typeof(string) ),new DataColumn("XINSTITUTE_NAME ",typeof(string) ),
//                    new DataColumn("XDEGREE_YEAR",typeof(string) ),new DataColumn("XROLLNO ",typeof(string) ),new DataColumn("XTOTAL_MARKS",typeof(string) ),new DataColumn("XOBTAINED_MARKS ",typeof(string) ),
//                    new DataColumn("XGRADE_ID ",typeof(string) ),new DataColumn("XGRADE_DESC ",typeof(string) ),new DataColumn("ACADEMIC_PERIOD ",typeof(float ) ),new DataColumn("INSTALLMENT_FLAG_DateTime  ",typeof(DateTime )),
//                    new DataColumn("INSTALLMENT_FLAG",typeof(float ) ),new DataColumn("FIRST_INS_PAID_FLAG_DateTime ",typeof(DateTime )),new DataColumn("FIRST_INS_PAID_FLAG ",typeof(float ) ),new DataColumn("INSTALLMENT_REVISE_FLAG ",typeof(float ) ),
//                    new DataColumn("UCODE ",typeof(float ) ),new DataColumn("ENT_DATE",typeof(string) ),new DataColumn("LAST_UPDATE_BY",typeof(string) ),new DataColumn("LAST_UPDATE_DATE",typeof(string) ),
//                    new DataColumn("ACTIVE_FLAG ",typeof(float ) ),new DataColumn("PROGRAM_ID_2",typeof(float ) ),new DataColumn("PROGRAM_NAME_1",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME_1",typeof(string) ),
//                    new DataColumn("PROGRAM_TENURE_1",typeof(float ) ),new DataColumn("GRP_ID_1",typeof(float ) ),new DataColumn("UCODE_1 ",typeof(float ) ),new DataColumn("ENT_DATE_1",typeof(string) ),
//                    new DataColumn("LAST_UPDATE_BY_1",typeof(string) ),new DataColumn("LAST_UPDATE_DATE_1",typeof(string) ),new DataColumn("ACTIVE_FLAG_1 ",typeof(float ) ),new DataColumn("PROGRAM_ID_3",typeof(float ) ),
//                    new DataColumn("PROGRAM_LINE_ID_1 ",typeof(float ) ),new DataColumn("PROGRAM_LINE_NAME_1 ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME_1 ",typeof(string) ),new DataColumn("GENDER_ID ",typeof(float ) ),
//                    new DataColumn("SHIFT_ID_1",typeof(float ) ),new DataColumn("UCODE_2 ",typeof(float ) ),new DataColumn("ENT_DATE_2",typeof(string) ),new DataColumn("LAST_UPDATE_BY_2",typeof(string) ),
//                    new DataColumn("LAST_UPDATE_DATE_2",typeof(string) ),new DataColumn("ACTIVE_FLAG_2 ",typeof(float ) ),new DataColumn("ReferralInstitute ",typeof(string)),new DataColumn("ReferralPersonName",typeof(string)),
//                    new DataColumn("ReferralCommission",typeof(decimal ) ),new DataColumn("MatricRollNumber",typeof(int ) ),new DataColumn("PresentAddressCityID",typeof(int ) ),new DataColumn("PresentAddressAreaID",typeof(int ) ),
//                    new DataColumn("PRESENT_ADDRESS ",typeof(string) ),new DataColumn("PermanentAddressCityID",typeof(int ) ),new DataColumn("PermanentAddressAreaID",typeof(int ) ),new DataColumn("PERMANENT_ADDRESS ",typeof(string) ),
//                    new DataColumn("BoardRegisterationNumber",typeof(string)),new DataColumn("SectionBatchID",typeof(long )),new DataColumn("Class_Title",typeof(string) ),new DataColumn("SectionBatchTitle ",typeof(string)),new DataColumn("RollNumber",typeof(string))
//        }
//        );

//    if (!ModelState.IsValid)
//    {
//        return "ISSUE WITH THE PROVIDED DATA";
//    }
//    if (model.isFromInstitute == true)
//    {
//        string AspEmail = model.InstituteID.ToString() + model.STUDENT_ID.ToString() + "@alumni.com";
//        var user = new ApplicationUser() { UserName = AspEmail, Email = AspEmail };
//        IdentityResult result = await UserManager.CreateAsync(user, "iuytrewq");  //Default Password
//        if (!result.Succeeded)
//        {
//            return "USER EMAIL/PASSWORD ISSUE";
//        }

//        UserDT.Rows.Add(
//        user.Id, model.StudentID, model.FirstName, model.LastName, model.FirstName,
//        model.COUNTRY_ID, null, model.PROVINCE_ID, null,
//        model.PresentAddressCityID, null, model.PresentAddressAreaID, null, model.PRESENT_ADDRESS,
//        model.COUNTRY_ID, null, model.PROVINCE_ID, null,
//        model.PermanentAddressCityID, null, model.PermanentAddressAreaID, null, model.PERMANENT_ADDRESS,
//        0, model.SMS_MOBILE_NO, model.FATHER_MOBILE_NO, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//        model.UserAddedBy);

//        AlumniDT.Rows.Add(
//        model.StudentID, model.UserID, model.FirstName, model.LastName, model.Surname, model.DOB
//        , model.GenderID, model.DisplayPicture, model.AddedDateTime, model.Status, model.PROGRAM_ID, model.TRNNO, model.TRNDATE
//        , model.STUDENT_ID, model.FORM_NO, model.AYID, model.AY_DESC, model.CAMPAIGN_ID, model.CAMPAIGN_NAME, model.CAMPAIGN_SHORT_NAME
//        , model.CMPCODE, model.CMPNAME, model.CMP_SHORT_NAME, model.SEGCODE, model.SEGNAME, model.SEG_SHORT_NAME, model.ACCOUNT_NO
//        , model.FYID, model.INQ_TYPE, model.INQ_TYPE_DESC, model.INQUIRY_TYPE, model.INQUIRY_TYPE_DESC, model.ADMISSION_TYPE, model.ADMISSION_TYPE_DESC
//        , model.PRINCIPAL_VERIFY, model.PRINCIPAL_VERIFY_DATE, model.SHIFT_ID, model.SHIFT_DESC, model.PART, model.PRE_FLAG, model.PRE_FLAG_DATE
//        , model.PRE_FLAG_UCODE, model.HEIGHT, model.WAIST, model.FirstName, model.LAST_NAME, model.FirstName, model.DOB1, model.GENDER
//        , model.GENDER_DESC, model.FORMB_CNIC, model.EMAIL_ADDRESS, model.PIC_PATH, model.MOBILE_NO, model.LANDLINE_NO, model.FATHER_NAME, model.FATHER_MOBILE_NO
//        , model.FATHER_CNIC, model.MOTHER_NAME, model.MOTHER_MOBILE_NO, model.MOTHER_CNIC, model.GUARDIAN_NAME, model.GUARDIAN_CNIC, model.GUARDIAN_MOBILE_NO
//        , model.SMS_MOBILE_NO_TYPE, model.SMS_MOBILE_NO_TYPE_DESC, model.SMS_MOBILE_NO, model.SMS_MOBILE_NO_CNIC, model.KINSHIP_STUDENT_ID, model.SIBLING_STUDENT_ID
//        , model.SECTION_ID, model.SECTION_NAME, model.SECTION_SHORT_NAME, model.ROLL_NO, model.FEE_ID, model.ADMISSION_FEE, model.MISC_FEE, model.TUTION_FEE
//        , model.TOTAL_FEE, model.ADMISSION_DISCOUNT, model.MISC_DISCOUNT, model.TUTION_DISCOUNT, model.TOTAL_DISCOUNT, model.PAYABLE_ADMISSION_FEE, model.PAYABLE_MISC_FEE
//        , model.PAYABLE_TUTION_FEE, model.TOTAL_PAYABLE_ADMISSION_FEE, model.TOTAL_PAYABLE_TUTION_FEE, model.TOTAL_PAYABLE_TUTION_MISC_FEE, model.STRUCKOFF_FLAG, model.STRUCKOFF_BY
//        , model.STRUCKOFF_DATE, model.PROMOTE_FLAG, model.PROMOTE_BY, model.PROMOTE_DATE, model.PASSOUT_FLAG, model.PASSOUT_BY, model.PASSOUT_DATE, model.LEFT_FLAG
//        , model.LEFT_BY, model.LEFT_DATE, model.DROPOFF_FLAG, model.DROPOFF_DATE, model.DROPOFF_BY, model.TRANSPORT_STOP_ID, model.TRANSPORT_STOP_AMOUNT, model.TRANSPORT_STOP_DATE
//        , model.TRANSPORT_DISCOUNT, model.TRANSPORT_EXTRA_AMT, model.PAYABLE_TRANSPORT_AMOUNT, model.COUNTRY_ID, model.COUNTRY_DESC, model.PROVINCE_ID
//        , model.PROVINCE_DESC, model.CITY_DESC, model.LOCATION_DESC, model.LEVEL_ID, model.LEVEL_NAME, model.LEVEL_SHORT_NAME, model.CATEGORY_ID
//        , model.CATEGORY_NAME, model.CATEGORY_SHORT_NAME, model.GRP_ID, model.GRP_NAME, model.GRP_SHORT_NAME, model.PROGRAM_ID_1, model.PROGRAM_NAME, model.PROGRAM_SHORT_NAME
//        , model.PROGRAM_TENURE, model.PROGRAM_LINE_ID, model.PROGRAM_LINE_NAME, model.PROGRAM_LINE_SHORT_NAME, model.REFERENCE_ID, model.REFERENCE_SOURCE, model.CMP_REFERENCE
//        , model.CMP_REFERENCE_DETAIL, model.PRODUCT_SALE_FLAG, model.PRODUCT_ID, model.PRODUCT_PRICE, model.MATURE_FLAG, model.MATURE_DATE, model.REMARKS
//        , model.XQUALIFICATION, model.XINSTITUTE_NAME, model.XDEGREE_YEAR, model.XROLLNO, model.XTOTAL_MARKS, model.XOBTAINED_MARKS, model.XGRADE_ID, model.XGRADE_DESC
//        , model.ACADEMIC_PERIOD, model.INSTALLMENT_FLAG_DATETIME, model.INSTALLMENT_FLAG, model.FIRST_INS_PAID_FLAG_DATETIME, model.FIRST_INS_PAID_FLAG, model.INSTALLMENT_REVISE_FLAG
//        , model.UCODE, model.ENT_DATE, model.LAST_UPDATE_BY, model.LAST_UPDATE_DATE, model.ACTIVE_FLAG, model.PROGRAM_ID_2, model.PROGRAM_NAME_1, model.PROGRAM_SHORT_NAME_1
//        , model.PROGRAM_TENURE_1, model.GRP_ID_1, model.UCODE_1, model.ENT_DATE_1, model.LAST_UPDATE_BY_1, model.LAST_UPDATE_DATE_1, model.ACTIVE_FLAG_1
//        , model.PROGRAM_ID_3, model.PROGRAM_LINE_ID_1, model.PROGRAM_LINE_NAME_1, model.PROGRAM_LINE_SHORT_NAME_1, model.GENDER_ID, model.SHIFT_ID_1
//        , model.UCODE_2, model.ENT_DATE_2, model.LAST_UPDATE_BY_2, model.LAST_UPDATE_DATE_2, model.ACTIVE_FLAG_2, model.ReferralInstitute, model.ReferralPersonName
//        , model.ReferralCommission, model.MatricRollNumber, model.PresentAddressCityID, model.PresentAddressAreaID, model.PRESENT_ADDRESS, model.PermanentAddressCityID, model.PermanentAddressAreaID
//        , model.PERMANENT_ADDRESS, model.BoardRegisterationNumber, model.SectionBatchID, model.Class_Title, model.SectionBatchTitle, model.RollNumber
//        );
//    }
//    else
//    {
//        var user = new ApplicationUser() { UserName = model.Email, Email = model.Email };
//        IdentityResult result = await UserManager.CreateAsync(user, model.Password);
//        if (!result.Succeeded)
//        {
//            return "USER EMAIL/PASSWORD ISSUE";
//        }

//        UserDT.Rows.Add(
//        user.Id, model.StudentID, model.FirstName, model.LastName, model.FullName,
//        model.presentAddressObj.PresentAddressCountryID, model.presentAddressObj.PresentAddressCountryTitle, model.presentAddressObj.PresentAddressStateID, model.presentAddressObj.PresentAddressStateTitle,
//        model.presentAddressObj.PresentAddressCityID, model.presentAddressObj.PresentAddressCityTitle, model.presentAddressObj.PresentAddressAreaID, model.presentAddressObj.PresentAddressAreaTitle, model.presentAddressObj.PresentStreetAddress,
//        model.permanentAddressObj.PermanentAddressCountryID, model.permanentAddressObj.PermanentAddressCountryTitle, model.permanentAddressObj.PermanentAddressStateID, model.permanentAddressObj.PermanentAddressStateTitle,
//        model.permanentAddressObj.PermanentAddressCityID, model.permanentAddressObj.PermanentAddressCityTitle, model.permanentAddressObj.PermanentAddressAreaID, model.permanentAddressObj.PermanentAddressAreaTitle, model.permanentAddressObj.PermanentStreetAddress,
//        0, model.ContactNumber, model.ContactNumber2, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//        model.UserAddedBy);
//    }
//    var UserDetailsList = new SqlParameter("@UsersDetails", SqlDbType.Structured);
//    UserDetailsList.TypeName = "dbo._USERS_";
//    UserDetailsList.Value = UserDT;

//    var AlumniUserDetailsList = new SqlParameter("@AlumniUserDetails", SqlDbType.Structured);
//    AlumniUserDetailsList.TypeName = "dbo.ALUMNI_STUDENTS";
//    AlumniUserDetailsList.Value = AlumniDT;

//    using (Entities entities2 = new Entities())
//    {
//        string command = "";
//        if (UserDT.Rows.Count > 0)
//        {
//            command = "EXEC USERS_ADD_USER_BY_USER_TYPE_ID @UsersDetails";
//            entities2.Database.ExecuteSqlCommand(command, UserDetailsList);
//        }

//        if (AlumniDT.Rows.Count > 0)
//        {
//            command = "EXEC USERS_ADD_ALUMNI_STUDENTS @AlumniUserDetails";
//            entities2.Database.ExecuteSqlCommand(command, AlumniUserDetailsList);
//        }

//    }
//    UserDT.Clear();
//    UserDT.Dispose();
//    AlumniDT.Clear();
//    AlumniDT.Dispose();
//    return "ADDED SUCCESSFULLY";
//}
#endregion


#region REGISTER_VALID_API(DONOT REMOVE)
//// POST api/Account/RegisterBulkUsers
//[AllowAnonymous]
//[Route("RegisterBulkUsers")]
//public async Task<string> RegisterBulkUsers(AccountUserHelper.UserProfile model)
//{
//    DataTable UserDT = new DataTable();
//    DataTable AlumniDT = new DataTable();

//    UserDT.Columns.AddRange(new DataColumn[]
//        {
//                    new DataColumn("AspNetUserID",typeof(string)),new DataColumn("StudentID",typeof(long)),new DataColumn("FirstName",typeof(string)),new DataColumn("LastName",typeof(string)),new DataColumn("FullName",typeof(string)),
//                    new DataColumn("PresentAddressCountryID",typeof(int)),new DataColumn("PresentAddressCountryTitle",typeof(string)),
//                    new DataColumn("PresentAddressStateID",typeof(int)),new DataColumn("PresentAddressStateTitle",typeof(string)),
//                    new DataColumn("PresentAddressCityID",typeof(int)),new DataColumn("PresentAddressCityTitle",typeof(string)),
//                    new DataColumn("PresentAddressAreaID",typeof(int)),new DataColumn("PresentAddressAreaTitle",typeof(string)),
//                    new DataColumn("PresentStreetAddress",typeof(string)),
//                    new DataColumn("PermanentAddressCountryID",typeof(int)),new DataColumn("PermanentAddressCountryTitle",typeof(string)),
//                    new DataColumn("PermanentAddressStateID",typeof(int)),new DataColumn("PermanentAddressStateTitle",typeof(string)),
//                    new DataColumn("PermanentAddressCityID",typeof(int)),new DataColumn("PermanentAddressCityTitle",typeof(string)),
//                    new DataColumn("PermanentAddressAreaID",typeof(int)),new DataColumn("PermanentAddressAreaTitle",typeof(string)),
//                    new DataColumn("PermanentStreetAddress",typeof(string)),
//                    new DataColumn("ProfileCompletionPercentage",typeof(float)),new DataColumn("ContactNumber",typeof(string)),new DataColumn("ContactNumber2",typeof(string)),
//                    new DataColumn("InstituteID",typeof(int)),new DataColumn("UserTypeID",typeof(int)),new DataColumn("UserTypeTitle",typeof(string)),new DataColumn("UserAddedBy",typeof(string))
//        }
//        );

//    AlumniDT.Columns.AddRange(new DataColumn[]
//        {
//                    new DataColumn("StudentID",typeof(long)),new DataColumn("UserID",typeof(string)), new DataColumn("FirstName",typeof(string) ),new DataColumn("LastName",typeof(string)),new DataColumn("Surname ",typeof(string)),
//                    new DataColumn("DOB" ,typeof(DateTime)),new DataColumn("GenderID",typeof(int)),new DataColumn("DisplayPicture",typeof(string)),new DataColumn("AddedDateTime",typeof(DateTime)),new DataColumn("Status",typeof(bool) ),
//                    new DataColumn("PROGRAM_ID",typeof(float)),new DataColumn("TRNNO",typeof(float) ),new DataColumn("TRNDATE ",typeof(string)),new DataColumn("STUDENT_ID",typeof(float)),
//                    new DataColumn("FORM_NO ",typeof(string)),new DataColumn("AYID",typeof(float)),new DataColumn("AY_DESC ",typeof(string)),new DataColumn("CAMPAIGN_ID ",typeof(float)),new DataColumn("CAMPAIGN_NAME ",typeof(string) ),
//                    new DataColumn("CAMPAIGN_SHORT_NAME ",typeof(string) ),new DataColumn("CMPCODE ",typeof(float)),new DataColumn("CMPNAME ",typeof(string)),new DataColumn("CMP_SHORT_NAME",typeof(string) ),
//                    new DataColumn("SEGCODE ",typeof(float)),new DataColumn("SEGNAME ",typeof(string)),new DataColumn("SEG_SHORT_NAME",typeof(string) ),new DataColumn("ACCOUNT_NO",typeof(string) ),
//                    new DataColumn("FYID",typeof(float)),new DataColumn("INQ_TYPE",typeof(float)),new DataColumn("INQ_TYPE_DESC ",typeof(string) ),new DataColumn("INQUIRY_TYPE",typeof(string) ),
//                    new DataColumn("INQUIRY_TYPE_DESC ",typeof(string) ),new DataColumn("ADMISSION_TYPE",typeof(float)),new DataColumn("ADMISSION_TYPE_DESC ",typeof(string) ),new DataColumn("PRINCIPAL_VERIFY",typeof(float) ),
//                    new DataColumn("PRINCIPAL_VERIFY_DATE ",typeof(string) ),new DataColumn("SHIFT_ID",typeof(string)),new DataColumn("SHIFT_DESC",typeof(string)),new DataColumn("PART",typeof(float) ),
//                    new DataColumn("PRE_FLAG",typeof(float) ),new DataColumn("PRE_FLAG_DATE ",typeof(string)),new DataColumn("PRE_FLAG_UCODE",typeof(string)),new DataColumn("HEIGHT",typeof(string) ),
//                    new DataColumn("WAIST ",typeof(string) ),new DataColumn("FIRST_NAME",typeof(string)),new DataColumn("LAST_NAME ",typeof(string)),new DataColumn("FULL_NAME ",typeof(string)),
//                    new DataColumn("DOB1",typeof(string)),new DataColumn("GENDER",typeof(string)),new DataColumn("GENDER_DESC ",typeof(string)),new DataColumn("FORMB_CNIC",typeof(string)),
//                    new DataColumn("EMAIL_ADDRESS ",typeof(string)),new DataColumn("PIC_PATH",typeof(string)),new DataColumn("MOBILE_NO ",typeof(string)),new DataColumn("LANDLINE_NO ",typeof(string)),
//                    new DataColumn("FATHER_NAME ",typeof(string)),new DataColumn("FATHER_MOBILE_NO",typeof(string)),new DataColumn("FATHER_CNIC ",typeof(string)),new DataColumn("MOTHER_NAME ",typeof(string)),new DataColumn("MOTHER_MOBILE_NO",typeof(string)),
//                    new DataColumn("MOTHER_CNIC ",typeof(string)),new DataColumn("GUARDIAN_NAME ",typeof(string)),new DataColumn("GUARDIAN_CNIC ",typeof(string)),new DataColumn("GUARDIAN_MOBILE_NO",typeof(string)),
//                    new DataColumn("SMS_MOBILE_NO_TYPE",typeof(string)),new DataColumn("SMS_MOBILE_NO_TYPE_DESC ",typeof(string)),new DataColumn("SMS_MOBILE_NO ",typeof(string)),new DataColumn("SMS_MOBILE_NO_CNIC",typeof(string)),
//                    new DataColumn("KINSHIP_STUDENT_ID",typeof(string)),new DataColumn("SIBLING_STUDENT_ID",typeof(string)),new DataColumn("SECTION_ID",typeof(float) ),new DataColumn("SECTION_NAME",typeof(string) ),
//                    new DataColumn("SECTION_SHORT_NAME",typeof(string) ),new DataColumn("ROLL_NO ",typeof(float)),new DataColumn("FEE_ID",typeof(float)),new DataColumn("ADMISSION_FEE ",typeof(float)),
//                    new DataColumn("MISC_FEE",typeof(float)),new DataColumn("TUTION_FEE",typeof(float)),new DataColumn("TOTAL_FEE ",typeof(float)),new DataColumn("ADMISSION_DISCOUNT",typeof(float)),
//                    new DataColumn("MISC_DISCOUNT ",typeof(float)),new DataColumn("TUTION_DISCOUNT ",typeof(float)),new DataColumn("TOTAL_DISCOUNT",typeof(float)),new DataColumn("PAYABLE_ADMISSION_FEE ",typeof(float)),
//                    new DataColumn("PAYABLE_MISC_FEE",typeof(float)),new DataColumn("PAYABLE_TUTION_FEE",typeof(float)),new DataColumn("TOTAL_PAYABLE_ADMISSION_FEE ",typeof(float)),new DataColumn("TOTAL_PAYABLE_TUTION_FEE",typeof(float)),
//                    new DataColumn("TOTAL_PAYABLE_TUTION_MISC_FEE ",typeof(float)),new DataColumn("STRUCKOFF_FLAG",typeof(bool) ),new DataColumn("STRUCKOFF_BY",typeof(string) ),new DataColumn("STRUCKOFF_DATE",typeof(string) ),
//                    new DataColumn("PROMOTE_FLAG",typeof(bool) ),new DataColumn("PROMOTE_BY",typeof(float) ),new DataColumn("PROMOTE_DATE",typeof(string) ),new DataColumn("PASSOUT_FLAG",typeof(bool) ),new DataColumn("PASSOUT_BY",typeof(string) ),
//                    new DataColumn("PASSOUT_DATE",typeof(string) ),new DataColumn("LEFT_FLAG ",typeof(bool) ),new DataColumn("LEFT_BY ",typeof(string) ),new DataColumn("LEFT_DATE ",typeof(string) ),new DataColumn("DROPOFF_FLAG",typeof(bool) ),
//                    new DataColumn("DROPOFF_DATE",typeof(string) ),new DataColumn("DROPOFF_BY",typeof(string) ),new DataColumn("TRANSPORT_STOP_ID ",typeof(string) ),new DataColumn("TRANSPORT_STOP_AMOUNT ",typeof(float) ),new DataColumn("TRANSPORT_STOP_DATE ",typeof(string) ),
//                    new DataColumn("TRANSPORT_DISCOUNT",typeof(string) ),new DataColumn("TRANSPORT_EXTRA_AMT ",typeof(string) ),new DataColumn("PAYABLE_TRANSPORT_AMOUNT",typeof(float) ),new DataColumn("COUNTRY_ID",typeof(float) ),
//                    new DataColumn("COUNTRY_DESC",typeof(string) ),new DataColumn("PROVINCE_ID ",typeof(float) ),new DataColumn("PROVINCE_DESC ",typeof(string) ),new DataColumn("CITY_DESC ",typeof(string) ),
//                    new DataColumn("LOCATION_DESC ",typeof(string) ),new DataColumn("LEVEL_ID",typeof(float) ),new DataColumn("LEVEL_NAME",typeof(string) ),new DataColumn("LEVEL_SHORT_NAME",typeof(string) ),
//                    new DataColumn("CATEGORY_ID ",typeof(float) ),new DataColumn("CATEGORY_NAME ",typeof(string) ),new DataColumn("CATEGORY_SHORT_NAME ",typeof(string) ),new DataColumn("GRP_ID",typeof(float) ),
//                    new DataColumn("GRP_NAME",typeof(string) ),new DataColumn("GRP_SHORT_NAME",typeof(string) ),new DataColumn("PROGRAM_ID_1",typeof(float) ),new DataColumn("PROGRAM_NAME",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME",typeof(string) ),
//                    new DataColumn("PROGRAM_TENURE",typeof(float) ),new DataColumn("PROGRAM_LINE_ID ",typeof(float) ),new DataColumn("PROGRAM_LINE_NAME ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME ",typeof(string) ),
//                    new DataColumn("REFERENCE_ID",typeof(string) ),new DataColumn("REFERENCE_SOURCE",typeof(string) ),new DataColumn("CMP_REFERENCE ",typeof(string) ),new DataColumn("CMP_REFERENCE_DETAIL",typeof(string) ),
//                    new DataColumn("PRODUCT_SALE_FLAG ",typeof(float) ),new DataColumn("PRODUCT_ID",typeof(string) ),new DataColumn("PRODUCT_PRICE ",typeof(string) ),new DataColumn("MATURE_FLAG ",typeof(float) ),
//                    new DataColumn("MATURE_DATE ",typeof(string) ),new DataColumn("REMARKS ",typeof(string) ),new DataColumn("XQUALIFICATION",typeof(string) ),new DataColumn("XINSTITUTE_NAME ",typeof(string) ),
//                    new DataColumn("XDEGREE_YEAR",typeof(string) ),new DataColumn("XROLLNO ",typeof(string) ),new DataColumn("XTOTAL_MARKS",typeof(string) ),new DataColumn("XOBTAINED_MARKS ",typeof(string) ),
//                    new DataColumn("XGRADE_ID ",typeof(string) ),new DataColumn("XGRADE_DESC ",typeof(string) ),new DataColumn("ACADEMIC_PERIOD ",typeof(float) ),new DataColumn("INSTALLMENT_FLAG_DATETIME ",typeof(DateTime)),
//                    new DataColumn("INSTALLMENT_FLAG",typeof(float) ),new DataColumn("FIRST_INS_PAID_FLAG_DATETIME",typeof(DateTime)),new DataColumn("FIRST_INS_PAID_FLAG ",typeof(float) ),new DataColumn("INSTALLMENT_REVISE_FLAG ",typeof(float) ),
//                    new DataColumn("UCODE ",typeof(float) ),new DataColumn("ENT_DATE",typeof(string) ),new DataColumn("LAST_UPDATE_BY",typeof(string) ),new DataColumn("LAST_UPDATE_DATE",typeof(string) ),
//                    new DataColumn("ACTIVE_FLAG ",typeof(float) ),new DataColumn("PROGRAM_ID_2",typeof(float) ),new DataColumn("PROGRAM_NAME_1",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME_1",typeof(string) ),
//                    new DataColumn("PROGRAM_TENURE_1",typeof(float) ),new DataColumn("GRP_ID_1",typeof(float) ),new DataColumn("UCODE_1 ",typeof(float) ),new DataColumn("ENT_DATE_1",typeof(string) ),
//                    new DataColumn("LAST_UPDATE_BY_1",typeof(string) ),new DataColumn("LAST_UPDATE_DATE_1",typeof(string) ),new DataColumn("ACTIVE_FLAG_1 ",typeof(float) ),new DataColumn("PROGRAM_ID_3",typeof(float) ),
//                    new DataColumn("PROGRAM_LINE_ID_1 ",typeof(float) ),new DataColumn("PROGRAM_LINE_NAME_1 ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME_1 ",typeof(string) ),new DataColumn("GENDER_ID ",typeof(float) ),
//                    new DataColumn("SHIFT_ID_1",typeof(float) ),new DataColumn("UCODE_2 ",typeof(float) ),new DataColumn("ENT_DATE_2",typeof(string) ),new DataColumn("LAST_UPDATE_BY_2",typeof(string) ),
//                    new DataColumn("LAST_UPDATE_DATE_2",typeof(string) ),new DataColumn("ACTIVE_FLAG_2 ",typeof(float) ),new DataColumn("ReferralInstitute ",typeof(string)),new DataColumn("ReferralPersonName",typeof(string)),
//                    new DataColumn("ReferralCommission",typeof(decimal) ),new DataColumn("MatricRollNumber",typeof(int) ),new DataColumn("PresentAddressCityID",typeof(int) ),new DataColumn("PresentAddressAreaID",typeof(int) ),
//                    new DataColumn("PRESENT_ADDRESS ",typeof(string) ),new DataColumn("PermanentAddressCityID",typeof(int) ),new DataColumn("PermanentAddressAreaID",typeof(int) ),new DataColumn("PERMANENT_ADDRESS ",typeof(string) ),
//                    new DataColumn("BoardRegisterationNumber",typeof(string)),new DataColumn("SectionBatchID",typeof(long)),new DataColumn("Class_Title",typeof(string) ),new DataColumn("SectionBatchTitle ",typeof(string)),new DataColumn("RollNumber",typeof(string))
//        }
//        );

//    if (!ModelState.IsValid)
//    {
//        return "ISSUE WITH THE PROVIDED DATA";
//    }
//    if (model.isFromInstitute == true)
//    {
//        bool IsSentFromAspireByAPI = true;   //This bit is used for API call Directed from Aspire's Front to Stop one check
//        if (model.AlumniStudentsList == null)
//        {
//            using (Entities entities = new Entities())
//            {
//                model.AlumniStudentsList = entities.USERS_GET_ALUMNI_STUDENTS(model.CmpCode, model.SegCode).ToList<USERS_GET_ALUMNI_STUDENTS_Result>();
//                IsSentFromAspireByAPI = false;
//            }
//        }
//        if (model.AlumniStudentsList.Count > 0)
//        {
//            foreach (var alumniStudent in model.AlumniStudentsList)
//            {
//                string AspEmail = model.InstituteID.ToString() + alumniStudent.STUDENT_ID.ToString() + "@alumni.com";
//                var user = new ApplicationUser() { UserName = AspEmail, Email = AspEmail };
//                IdentityResult result = await UserManager.CreateAsync(user, "iuytrewq");  //Default Password
//                if (!result.Succeeded)
//                {
//                    return "USER EMAIL/PASSWORD ISSUE";
//                }

//                UserDT.Rows.Add(
//                user.Id, alumniStudent.StudentID, alumniStudent.FIRST_NAME, alumniStudent.LAST_NAME, alumniStudent.FULL_NAME,
//                alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
//                alumniStudent.PresentAddressCityID, null, alumniStudent.PresentAddressAreaID, null, alumniStudent.PRESENT_ADDRESS,
//                alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
//                alumniStudent.PermanentAddressCityID, null, alumniStudent.PermanentAddressAreaID, null, alumniStudent.PERMANENT_ADDRESS,
//                0, alumniStudent.MOBILE_NO, alumniStudent.SMS_MOBILE_NO, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//                model.UserAddedBy);

//                if (IsSentFromAspireByAPI == true)
//                {
//                    AlumniDT.Rows.Add(
//                    alumniStudent.StudentID, alumniStudent.UserID, alumniStudent.FirstName, alumniStudent.LastName, alumniStudent.Surname, alumniStudent.DOB
//                    , alumniStudent.GenderID, alumniStudent.DisplayPicture, alumniStudent.AddedDateTime, alumniStudent.Status, alumniStudent.PROGRAM_ID, alumniStudent.TRNNO, alumniStudent.TRNDATE
//                    , alumniStudent.STUDENT_ID, alumniStudent.FORM_NO, alumniStudent.AYID, alumniStudent.AY_DESC, alumniStudent.CAMPAIGN_ID, alumniStudent.CAMPAIGN_NAME, alumniStudent.CAMPAIGN_SHORT_NAME
//                    , alumniStudent.CMPCODE, alumniStudent.CMPNAME, alumniStudent.CMP_SHORT_NAME, alumniStudent.SEGCODE, alumniStudent.SEGNAME, alumniStudent.SEG_SHORT_NAME, alumniStudent.ACCOUNT_NO
//                    , alumniStudent.FYID, alumniStudent.INQ_TYPE, alumniStudent.INQ_TYPE_DESC, alumniStudent.INQUIRY_TYPE, alumniStudent.INQUIRY_TYPE_DESC, alumniStudent.ADMISSION_TYPE, alumniStudent.ADMISSION_TYPE_DESC
//                    , alumniStudent.PRINCIPAL_VERIFY, alumniStudent.PRINCIPAL_VERIFY_DATE, alumniStudent.SHIFT_ID, alumniStudent.SHIFT_DESC, alumniStudent.PART, alumniStudent.PRE_FLAG, alumniStudent.PRE_FLAG_DATE
//                    , alumniStudent.PRE_FLAG_UCODE, alumniStudent.HEIGHT, alumniStudent.WAIST, alumniStudent.FIRST_NAME, alumniStudent.LAST_NAME, alumniStudent.FULL_NAME, alumniStudent.DOB1, alumniStudent.GENDER
//                    , alumniStudent.GENDER_DESC, alumniStudent.FORMB_CNIC, alumniStudent.EMAIL_ADDRESS, alumniStudent.PIC_PATH, alumniStudent.MOBILE_NO, alumniStudent.LANDLINE_NO, alumniStudent.FATHER_NAME, alumniStudent.FATHER_MOBILE_NO
//                    , alumniStudent.FATHER_CNIC, alumniStudent.MOTHER_NAME, alumniStudent.MOTHER_MOBILE_NO, alumniStudent.MOTHER_CNIC, alumniStudent.GUARDIAN_NAME, alumniStudent.GUARDIAN_CNIC, alumniStudent.GUARDIAN_MOBILE_NO
//                    , alumniStudent.SMS_MOBILE_NO_TYPE, alumniStudent.SMS_MOBILE_NO_TYPE_DESC, alumniStudent.SMS_MOBILE_NO, alumniStudent.SMS_MOBILE_NO_CNIC, alumniStudent.KINSHIP_STUDENT_ID, alumniStudent.SIBLING_STUDENT_ID
//                    , alumniStudent.SECTION_ID, alumniStudent.SECTION_NAME, alumniStudent.SECTION_SHORT_NAME, alumniStudent.ROLL_NO, alumniStudent.FEE_ID, alumniStudent.ADMISSION_FEE, alumniStudent.MISC_FEE, alumniStudent.TUTION_FEE
//                    , alumniStudent.TOTAL_FEE, alumniStudent.ADMISSION_DISCOUNT, alumniStudent.MISC_DISCOUNT, alumniStudent.TUTION_DISCOUNT, alumniStudent.TOTAL_DISCOUNT, alumniStudent.PAYABLE_ADMISSION_FEE, alumniStudent.PAYABLE_MISC_FEE
//                    , alumniStudent.PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_ADMISSION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_MISC_FEE, alumniStudent.STRUCKOFF_FLAG, alumniStudent.STRUCKOFF_BY
//                    , alumniStudent.STRUCKOFF_DATE, alumniStudent.PROMOTE_FLAG, alumniStudent.PROMOTE_BY, alumniStudent.PROMOTE_DATE, alumniStudent.PASSOUT_FLAG, alumniStudent.PASSOUT_BY, alumniStudent.PASSOUT_DATE, alumniStudent.LEFT_FLAG
//                    , alumniStudent.LEFT_BY, alumniStudent.LEFT_DATE, alumniStudent.DROPOFF_FLAG, alumniStudent.DROPOFF_DATE, alumniStudent.DROPOFF_BY, alumniStudent.TRANSPORT_STOP_ID, alumniStudent.TRANSPORT_STOP_AMOUNT, alumniStudent.TRANSPORT_STOP_DATE
//                    , alumniStudent.TRANSPORT_DISCOUNT, alumniStudent.TRANSPORT_EXTRA_AMT, alumniStudent.PAYABLE_TRANSPORT_AMOUNT, alumniStudent.COUNTRY_ID, alumniStudent.COUNTRY_DESC, alumniStudent.PROVINCE_ID
//                    , alumniStudent.PROVINCE_DESC, alumniStudent.CITY_DESC, alumniStudent.LOCATION_DESC, alumniStudent.LEVEL_ID, alumniStudent.LEVEL_NAME, alumniStudent.LEVEL_SHORT_NAME, alumniStudent.CATEGORY_ID
//                    , alumniStudent.CATEGORY_NAME, alumniStudent.CATEGORY_SHORT_NAME, alumniStudent.GRP_ID, alumniStudent.GRP_NAME, alumniStudent.GRP_SHORT_NAME, alumniStudent.PROGRAM_ID_1, alumniStudent.PROGRAM_NAME, alumniStudent.PROGRAM_SHORT_NAME
//                    , alumniStudent.PROGRAM_TENURE, alumniStudent.PROGRAM_LINE_ID, alumniStudent.PROGRAM_LINE_NAME, alumniStudent.PROGRAM_LINE_SHORT_NAME, alumniStudent.REFERENCE_ID, alumniStudent.REFERENCE_SOURCE, alumniStudent.CMP_REFERENCE
//                    , alumniStudent.CMP_REFERENCE_DETAIL, alumniStudent.PRODUCT_SALE_FLAG, alumniStudent.PRODUCT_ID, alumniStudent.PRODUCT_PRICE, alumniStudent.MATURE_FLAG, alumniStudent.MATURE_DATE, alumniStudent.REMARKS
//                    , alumniStudent.XQUALIFICATION, alumniStudent.XINSTITUTE_NAME, alumniStudent.XDEGREE_YEAR, alumniStudent.XROLLNO, alumniStudent.XTOTAL_MARKS, alumniStudent.XOBTAINED_MARKS, alumniStudent.XGRADE_ID, alumniStudent.XGRADE_DESC
//                    , alumniStudent.ACADEMIC_PERIOD, alumniStudent.INSTALLMENT_FLAG_DATETIME, alumniStudent.INSTALLMENT_FLAG, alumniStudent.FIRST_INS_PAID_FLAG_DATETIME, alumniStudent.FIRST_INS_PAID_FLAG, alumniStudent.INSTALLMENT_REVISE_FLAG
//                    , alumniStudent.UCODE, alumniStudent.ENT_DATE, alumniStudent.LAST_UPDATE_BY, alumniStudent.LAST_UPDATE_DATE, alumniStudent.ACTIVE_FLAG, alumniStudent.PROGRAM_ID_2, alumniStudent.PROGRAM_NAME_1, alumniStudent.PROGRAM_SHORT_NAME_1
//                    , alumniStudent.PROGRAM_TENURE_1, alumniStudent.GRP_ID_1, alumniStudent.UCODE_1, alumniStudent.ENT_DATE_1, alumniStudent.LAST_UPDATE_BY_1, alumniStudent.LAST_UPDATE_DATE_1, alumniStudent.ACTIVE_FLAG_1
//                    , alumniStudent.PROGRAM_ID_3, alumniStudent.PROGRAM_LINE_ID_1, alumniStudent.PROGRAM_LINE_NAME_1, alumniStudent.PROGRAM_LINE_SHORT_NAME_1, alumniStudent.GENDER_ID, alumniStudent.SHIFT_ID_1
//                    , alumniStudent.UCODE_2, alumniStudent.ENT_DATE_2, alumniStudent.LAST_UPDATE_BY_2, alumniStudent.LAST_UPDATE_DATE_2, alumniStudent.ACTIVE_FLAG_2, alumniStudent.ReferralInstitute, alumniStudent.ReferralPersonName
//                    , alumniStudent.ReferralCommission, alumniStudent.MatricRollNumber, alumniStudent.PresentAddressCityID, alumniStudent.PresentAddressAreaID, alumniStudent.PRESENT_ADDRESS, alumniStudent.PermanentAddressCityID, alumniStudent.PermanentAddressAreaID
//                    , alumniStudent.PERMANENT_ADDRESS, alumniStudent.BoardRegisterationNumber, alumniStudent.SectionBatchID, alumniStudent.Class_Title, alumniStudent.SectionBatchTitle, alumniStudent.RollNumber
//                    );
//                }

//            }
//        }
//    }
//    else
//    {
//        var user = new ApplicationUser() { UserName = model.Email, Email = model.Email };
//        IdentityResult result = await UserManager.CreateAsync(user, model.Password);
//        if (!result.Succeeded)
//        {
//            return "USER EMAIL/PASSWORD ISSUE";
//        }

//        UserDT.Rows.Add(
//        user.Id, model.StudentID, model.FirstName, model.LastName, model.FullName,
//        model.presentAddressObj.PresentAddressCountryID, model.presentAddressObj.PresentAddressCountryTitle, model.presentAddressObj.PresentAddressStateID, model.presentAddressObj.PresentAddressStateTitle,
//        model.presentAddressObj.PresentAddressCityID, model.presentAddressObj.PresentAddressCityTitle, model.presentAddressObj.PresentAddressAreaID, model.presentAddressObj.PresentAddressAreaTitle, model.presentAddressObj.PresentStreetAddress,
//        model.permanentAddressObj.PermanentAddressCountryID, model.permanentAddressObj.PermanentAddressCountryTitle, model.permanentAddressObj.PermanentAddressStateID, model.permanentAddressObj.PermanentAddressStateTitle,
//        model.permanentAddressObj.PermanentAddressCityID, model.permanentAddressObj.PermanentAddressCityTitle, model.permanentAddressObj.PermanentAddressAreaID, model.permanentAddressObj.PermanentAddressAreaTitle, model.permanentAddressObj.PermanentStreetAddress,
//        0, model.ContactNumber, model.ContactNumber2, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//        model.UserAddedBy);
//    }
//    var UserDetailsList = new SqlParameter("@UsersDetails", SqlDbType.Structured);
//    UserDetailsList.TypeName = "dbo._USERS_";
//    UserDetailsList.Value = UserDT;

//    var AlumniUserDetailsList = new SqlParameter("@AlumniUserDetails", SqlDbType.Structured);
//    AlumniUserDetailsList.TypeName = "dbo.ALUMNI_STUDENTS";
//    AlumniUserDetailsList.Value = AlumniDT;

//    using (Entities entities2 = new Entities())
//    {
//        string command = "";
//        if (UserDT.Rows.Count > 0)
//        {
//            command = "EXEC USERS_ADD_USER_BY_USER_TYPE_ID @UsersDetails";
//            entities2.Database.ExecuteSqlCommand(command, UserDetailsList);
//        }

//        if (AlumniDT.Rows.Count > 0)
//        {
//            command = "EXEC USERS_ADD_ALUMNI_STUDENTS @AlumniUserDetails";
//            entities2.Database.ExecuteSqlCommand(command, AlumniUserDetailsList);
//        }

//    }
//    UserDT.Clear();
//    UserDT.Dispose();
//    AlumniDT.Clear();
//    AlumniDT.Dispose();
//    return "ADDED SUCCESSFULLY";
//}



#endregion


//// POST api/Account/RegisterBulkUsers
//[AllowAnonymous]
//[Route("RegisterBulkUsers")]
//public async Task<string> RegisterBulkUsers(AccountUserHelper.UserProfile model)
//{
//    DataTable UserDT = new DataTable();
//    DataTable AlumniDT = new DataTable();

//    UserDT.Columns.AddRange(new DataColumn[]
//        {
//            new DataColumn("AspNetUserID",typeof(string)),new DataColumn("StudentID",typeof(long)),new DataColumn("FirstName",typeof(string)),new DataColumn("LastName",typeof(string)),new DataColumn("FullName",typeof(string)),
//            new DataColumn("PresentAddressCountryID",typeof(int)),new DataColumn("PresentAddressCountryTitle",typeof(string)),
//            new DataColumn("PresentAddressStateID",typeof(int)),new DataColumn("PresentAddressStateTitle",typeof(string)),
//            new DataColumn("PresentAddressCityID",typeof(int)),new DataColumn("PresentAddressCityTitle",typeof(string)),
//            new DataColumn("PresentAddressAreaID",typeof(int)),new DataColumn("PresentAddressAreaTitle",typeof(string)),
//            new DataColumn("PresentStreetAddress",typeof(string)),
//            new DataColumn("PermanentAddressCountryID",typeof(int)),new DataColumn("PermanentAddressCountryTitle",typeof(string)),
//            new DataColumn("PermanentAddressStateID",typeof(int)),new DataColumn("PermanentAddressStateTitle",typeof(string)),
//            new DataColumn("PermanentAddressCityID",typeof(int)),new DataColumn("PermanentAddressCityTitle",typeof(string)),
//            new DataColumn("PermanentAddressAreaID",typeof(int)),new DataColumn("PermanentAddressAreaTitle",typeof(string)),
//            new DataColumn("PermanentStreetAddress",typeof(string)),
//            new DataColumn("ProfileCompletionPercentage",typeof(float)),new DataColumn("ContactNumber",typeof(string)),new DataColumn("ContactNumber2",typeof(string)),
//            new DataColumn("InstituteID",typeof(int)),new DataColumn("UserTypeID",typeof(int)),new DataColumn("UserTypeTitle",typeof(string)),new DataColumn("UserAddedBy",typeof(string))
//        }
//        );

//    AlumniDT.Columns.AddRange(new DataColumn[]
//        {
//            new DataColumn("StudentID",typeof(long)),new DataColumn("UserID",typeof(string)), new DataColumn("FirstName",typeof(string) ),new DataColumn("LastName",typeof(string)),new DataColumn("Surname ",typeof(string)),
//            new DataColumn("DOB" ,typeof(DateTime)),new DataColumn("GenderID",typeof(int)),new DataColumn("DisplayPicture",typeof(string)),new DataColumn("AddedDateTime",typeof(DateTime)),new DataColumn("Status",typeof(bool) ),
//            new DataColumn("PROGRAM_ID",typeof(float)),new DataColumn("TRNNO",typeof(float) ),new DataColumn("TRNDATE ",typeof(string)),new DataColumn("STUDENT_ID",typeof(float)),
//            new DataColumn("FORM_NO ",typeof(string)),new DataColumn("AYID",typeof(float)),new DataColumn("AY_DESC ",typeof(string)),new DataColumn("CAMPAIGN_ID ",typeof(float)),new DataColumn("CAMPAIGN_NAME ",typeof(string) ),
//            new DataColumn("CAMPAIGN_SHORT_NAME ",typeof(string) ),new DataColumn("CMPCODE ",typeof(float)),new DataColumn("CMPNAME ",typeof(string)),new DataColumn("CMP_SHORT_NAME",typeof(string) ),
//            new DataColumn("SEGCODE ",typeof(float)),new DataColumn("SEGNAME ",typeof(string)),new DataColumn("SEG_SHORT_NAME",typeof(string) ),new DataColumn("ACCOUNT_NO",typeof(string) ),
//            new DataColumn("FYID",typeof(float)),new DataColumn("INQ_TYPE",typeof(float)),new DataColumn("INQ_TYPE_DESC ",typeof(string) ),new DataColumn("INQUIRY_TYPE",typeof(string) ),
//            new DataColumn("INQUIRY_TYPE_DESC ",typeof(string) ),new DataColumn("ADMISSION_TYPE",typeof(float)),new DataColumn("ADMISSION_TYPE_DESC ",typeof(string) ),new DataColumn("PRINCIPAL_VERIFY",typeof(float) ),
//            new DataColumn("PRINCIPAL_VERIFY_DATE ",typeof(string) ),new DataColumn("SHIFT_ID",typeof(string)),new DataColumn("SHIFT_DESC",typeof(string)),new DataColumn("PART",typeof(float) ),
//            new DataColumn("PRE_FLAG",typeof(float) ),new DataColumn("PRE_FLAG_DATE ",typeof(string)),new DataColumn("PRE_FLAG_UCODE",typeof(string)),new DataColumn("HEIGHT",typeof(string) ),
//            new DataColumn("WAIST ",typeof(string) ),new DataColumn("FIRST_NAME",typeof(string)),new DataColumn("LAST_NAME ",typeof(string)),new DataColumn("FULL_NAME ",typeof(string)),
//            new DataColumn("DOB1",typeof(string)),new DataColumn("GENDER",typeof(string)),new DataColumn("GENDER_DESC ",typeof(string)),new DataColumn("FORMB_CNIC",typeof(string)),
//            new DataColumn("EMAIL_ADDRESS ",typeof(string)),new DataColumn("PIC_PATH",typeof(string)),new DataColumn("MOBILE_NO ",typeof(string)),new DataColumn("LANDLINE_NO ",typeof(string)),
//            new DataColumn("FATHER_NAME ",typeof(string)),new DataColumn("FATHER_MOBILE_NO",typeof(string)),new DataColumn("FATHER_CNIC ",typeof(string)),new DataColumn("MOTHER_NAME ",typeof(string)),new DataColumn("MOTHER_MOBILE_NO",typeof(string)),
//            new DataColumn("MOTHER_CNIC ",typeof(string)),new DataColumn("GUARDIAN_NAME ",typeof(string)),new DataColumn("GUARDIAN_CNIC ",typeof(string)),new DataColumn("GUARDIAN_MOBILE_NO",typeof(string)),
//            new DataColumn("SMS_MOBILE_NO_TYPE",typeof(string)),new DataColumn("SMS_MOBILE_NO_TYPE_DESC ",typeof(string)),new DataColumn("SMS_MOBILE_NO ",typeof(string)),new DataColumn("SMS_MOBILE_NO_CNIC",typeof(string)),
//            new DataColumn("KINSHIP_STUDENT_ID",typeof(string)),new DataColumn("SIBLING_STUDENT_ID",typeof(string)),new DataColumn("SECTION_ID",typeof(float) ),new DataColumn("SECTION_NAME",typeof(string) ),
//            new DataColumn("SECTION_SHORT_NAME",typeof(string) ),new DataColumn("ROLL_NO ",typeof(float)),new DataColumn("FEE_ID",typeof(float)),new DataColumn("ADMISSION_FEE ",typeof(float)),
//            new DataColumn("MISC_FEE",typeof(float)),new DataColumn("TUTION_FEE",typeof(float)),new DataColumn("TOTAL_FEE ",typeof(float)),new DataColumn("ADMISSION_DISCOUNT",typeof(float)),
//            new DataColumn("MISC_DISCOUNT ",typeof(float)),new DataColumn("TUTION_DISCOUNT ",typeof(float)),new DataColumn("TOTAL_DISCOUNT",typeof(float)),new DataColumn("PAYABLE_ADMISSION_FEE ",typeof(float)),
//            new DataColumn("PAYABLE_MISC_FEE",typeof(float)),new DataColumn("PAYABLE_TUTION_FEE",typeof(float)),new DataColumn("TOTAL_PAYABLE_ADMISSION_FEE ",typeof(float)),new DataColumn("TOTAL_PAYABLE_TUTION_FEE",typeof(float)),
//            new DataColumn("TOTAL_PAYABLE_TUTION_MISC_FEE ",typeof(float)),new DataColumn("STRUCKOFF_FLAG",typeof(bool) ),new DataColumn("STRUCKOFF_BY",typeof(string) ),new DataColumn("STRUCKOFF_DATE",typeof(string) ),
//            new DataColumn("PROMOTE_FLAG",typeof(bool) ),new DataColumn("PROMOTE_BY",typeof(float) ),new DataColumn("PROMOTE_DATE",typeof(string) ),new DataColumn("PASSOUT_FLAG",typeof(bool) ),new DataColumn("PASSOUT_BY",typeof(string) ),
//            new DataColumn("PASSOUT_DATE",typeof(string) ),new DataColumn("LEFT_FLAG ",typeof(bool) ),new DataColumn("LEFT_BY ",typeof(string) ),new DataColumn("LEFT_DATE ",typeof(string) ),new DataColumn("DROPOFF_FLAG",typeof(bool) ),
//            new DataColumn("DROPOFF_DATE",typeof(string) ),new DataColumn("DROPOFF_BY",typeof(string) ),new DataColumn("TRANSPORT_STOP_ID ",typeof(string) ),new DataColumn("TRANSPORT_STOP_AMOUNT ",typeof(float) ),new DataColumn("TRANSPORT_STOP_DATE ",typeof(string) ),
//            new DataColumn("TRANSPORT_DISCOUNT",typeof(string) ),new DataColumn("TRANSPORT_EXTRA_AMT ",typeof(string) ),new DataColumn("PAYABLE_TRANSPORT_AMOUNT",typeof(float) ),new DataColumn("COUNTRY_ID",typeof(float) ),
//            new DataColumn("COUNTRY_DESC",typeof(string) ),new DataColumn("PROVINCE_ID ",typeof(float) ),new DataColumn("PROVINCE_DESC ",typeof(string) ),new DataColumn("CITY_DESC ",typeof(string) ),
//            new DataColumn("LOCATION_DESC ",typeof(string) ),new DataColumn("LEVEL_ID",typeof(float) ),new DataColumn("LEVEL_NAME",typeof(string) ),new DataColumn("LEVEL_SHORT_NAME",typeof(string) ),
//            new DataColumn("CATEGORY_ID ",typeof(float) ),new DataColumn("CATEGORY_NAME ",typeof(string) ),new DataColumn("CATEGORY_SHORT_NAME ",typeof(string) ),new DataColumn("GRP_ID",typeof(float) ),
//            new DataColumn("GRP_NAME",typeof(string) ),new DataColumn("GRP_SHORT_NAME",typeof(string) ),new DataColumn("PROGRAM_ID_1",typeof(float) ),new DataColumn("PROGRAM_NAME",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME",typeof(string) ),
//            new DataColumn("PROGRAM_TENURE",typeof(float) ),new DataColumn("PROGRAM_LINE_ID ",typeof(float) ),new DataColumn("PROGRAM_LINE_NAME ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME ",typeof(string) ),
//            new DataColumn("REFERENCE_ID",typeof(string) ),new DataColumn("REFERENCE_SOURCE",typeof(string) ),new DataColumn("CMP_REFERENCE ",typeof(string) ),new DataColumn("CMP_REFERENCE_DETAIL",typeof(string) ),
//            new DataColumn("PRODUCT_SALE_FLAG ",typeof(float) ),new DataColumn("PRODUCT_ID",typeof(string) ),new DataColumn("PRODUCT_PRICE ",typeof(string) ),new DataColumn("MATURE_FLAG ",typeof(float) ),
//            new DataColumn("MATURE_DATE ",typeof(string) ),new DataColumn("REMARKS ",typeof(string) ),new DataColumn("XQUALIFICATION",typeof(string) ),new DataColumn("XINSTITUTE_NAME ",typeof(string) ),
//            new DataColumn("XDEGREE_YEAR",typeof(string) ),new DataColumn("XROLLNO ",typeof(string) ),new DataColumn("XTOTAL_MARKS",typeof(string) ),new DataColumn("XOBTAINED_MARKS ",typeof(string) ),
//            new DataColumn("XGRADE_ID ",typeof(string) ),new DataColumn("XGRADE_DESC ",typeof(string) ),new DataColumn("ACADEMIC_PERIOD ",typeof(float) ),new DataColumn("INSTALLMENT_FLAG_DATETIME ",typeof(DateTime)),
//            new DataColumn("INSTALLMENT_FLAG",typeof(float) ),new DataColumn("FIRST_INS_PAID_FLAG_DATETIME",typeof(DateTime)),new DataColumn("FIRST_INS_PAID_FLAG ",typeof(float) ),new DataColumn("INSTALLMENT_REVISE_FLAG ",typeof(float) ),
//            new DataColumn("UCODE ",typeof(float) ),new DataColumn("ENT_DATE",typeof(string) ),new DataColumn("LAST_UPDATE_BY",typeof(string) ),new DataColumn("LAST_UPDATE_DATE",typeof(string) ),
//            new DataColumn("ACTIVE_FLAG ",typeof(float) ),new DataColumn("PROGRAM_ID_2",typeof(float) ),new DataColumn("PROGRAM_NAME_1",typeof(string) ),new DataColumn("PROGRAM_SHORT_NAME_1",typeof(string) ),
//            new DataColumn("PROGRAM_TENURE_1",typeof(float) ),new DataColumn("GRP_ID_1",typeof(float) ),new DataColumn("UCODE_1 ",typeof(float) ),new DataColumn("ENT_DATE_1",typeof(string) ),
//            new DataColumn("LAST_UPDATE_BY_1",typeof(string) ),new DataColumn("LAST_UPDATE_DATE_1",typeof(string) ),new DataColumn("ACTIVE_FLAG_1 ",typeof(float) ),new DataColumn("PROGRAM_ID_3",typeof(float) ),
//            new DataColumn("PROGRAM_LINE_ID_1 ",typeof(float) ),new DataColumn("PROGRAM_LINE_NAME_1 ",typeof(string) ),new DataColumn("PROGRAM_LINE_SHORT_NAME_1 ",typeof(string) ),new DataColumn("GENDER_ID ",typeof(float) ),
//            new DataColumn("SHIFT_ID_1",typeof(float) ),new DataColumn("UCODE_2 ",typeof(float) ),new DataColumn("ENT_DATE_2",typeof(string) ),new DataColumn("LAST_UPDATE_BY_2",typeof(string) ),
//            new DataColumn("LAST_UPDATE_DATE_2",typeof(string) ),new DataColumn("ACTIVE_FLAG_2 ",typeof(float) ),new DataColumn("ReferralInstitute ",typeof(string)),new DataColumn("ReferralPersonName",typeof(string)),
//            new DataColumn("ReferralCommission",typeof(decimal) ),new DataColumn("MatricRollNumber",typeof(int) ),new DataColumn("PresentAddressCityID",typeof(int) ),new DataColumn("PresentAddressAreaID",typeof(int) ),
//            new DataColumn("PRESENT_ADDRESS ",typeof(string) ),new DataColumn("PermanentAddressCityID",typeof(int) ),new DataColumn("PermanentAddressAreaID",typeof(int) ),new DataColumn("PERMANENT_ADDRESS ",typeof(string) ),
//            new DataColumn("BoardRegisterationNumber",typeof(string)),new DataColumn("SectionBatchID",typeof(long)),new DataColumn("Class_Title",typeof(string) ),new DataColumn("SectionBatchTitle ",typeof(string)),new DataColumn("RollNumber",typeof(string))
//        }
//        );

//    if (!ModelState.IsValid)
//    {
//        return "-1";
//    }
//    if (model.isFromInstitute == true)
//    {
//        bool IsSentFromAspireByAPI = true;   //This bit is used for API call Directed from Aspire's Front to Stop one check
//        if (model.AlumniStudentsList == null)
//        {
//            using (Entities entities = new Entities())
//            {
//                model.AlumniStudentsList = entities.USERS_GET_ALUMNI_STUDENTS(model.CmpCode, model.SegCode).ToList<USERS_GET_ALUMNI_STUDENTS_Result>();
//                IsSentFromAspireByAPI = false;
//            }
//        }
//        if (model.AlumniStudentsList.Count > 0)
//        {
//            foreach (var alumniStudent in model.AlumniStudentsList)
//            {
//                string AspEmail = model.InstituteID.ToString() + alumniStudent.STUDENT_ID.ToString() + "@alumni.com";
//                var user = new ApplicationUser() { UserName = AspEmail, Email = AspEmail };
//                IdentityResult result = await UserManager.CreateAsync(user, "iuytrewq");  //Default Password
//                if (!result.Succeeded)
//                {
//                    return "-1";
//                }

//                UserDT.Rows.Add(
//                user.Id, alumniStudent.StudentID, alumniStudent.FIRST_NAME, alumniStudent.LAST_NAME, alumniStudent.FULL_NAME,
//                alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
//                alumniStudent.PresentAddressCityID, null, alumniStudent.PresentAddressAreaID, null, alumniStudent.PRESENT_ADDRESS,
//                alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
//                alumniStudent.PermanentAddressCityID, null, alumniStudent.PermanentAddressAreaID, null, alumniStudent.PERMANENT_ADDRESS,
//                0, alumniStudent.MOBILE_NO, alumniStudent.SMS_MOBILE_NO, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//                model.UserAddedBy);

//                if (IsSentFromAspireByAPI == true)
//                {
//                    AlumniDT.Rows.Add(
//                    alumniStudent.StudentID, alumniStudent.UserID, alumniStudent.FirstName, alumniStudent.LastName, alumniStudent.Surname, alumniStudent.DOB
//                    , alumniStudent.GenderID, alumniStudent.DisplayPicture, alumniStudent.AddedDateTime, alumniStudent.Status, alumniStudent.PROGRAM_ID, alumniStudent.TRNNO, alumniStudent.TRNDATE
//                    , alumniStudent.STUDENT_ID, alumniStudent.FORM_NO, alumniStudent.AYID, alumniStudent.AY_DESC, alumniStudent.CAMPAIGN_ID, alumniStudent.CAMPAIGN_NAME, alumniStudent.CAMPAIGN_SHORT_NAME
//                    , alumniStudent.CMPCODE, alumniStudent.CMPNAME, alumniStudent.CMP_SHORT_NAME, alumniStudent.SEGCODE, alumniStudent.SEGNAME, alumniStudent.SEG_SHORT_NAME, alumniStudent.ACCOUNT_NO
//                    , alumniStudent.FYID, alumniStudent.INQ_TYPE, alumniStudent.INQ_TYPE_DESC, alumniStudent.INQUIRY_TYPE, alumniStudent.INQUIRY_TYPE_DESC, alumniStudent.ADMISSION_TYPE, alumniStudent.ADMISSION_TYPE_DESC
//                    , alumniStudent.PRINCIPAL_VERIFY, alumniStudent.PRINCIPAL_VERIFY_DATE, alumniStudent.SHIFT_ID, alumniStudent.SHIFT_DESC, alumniStudent.PART, alumniStudent.PRE_FLAG, alumniStudent.PRE_FLAG_DATE
//                    , alumniStudent.PRE_FLAG_UCODE, alumniStudent.HEIGHT, alumniStudent.WAIST, alumniStudent.FIRST_NAME, alumniStudent.LAST_NAME, alumniStudent.FULL_NAME, alumniStudent.DOB1, alumniStudent.GENDER
//                    , alumniStudent.GENDER_DESC, alumniStudent.FORMB_CNIC, alumniStudent.EMAIL_ADDRESS, alumniStudent.PIC_PATH, alumniStudent.MOBILE_NO, alumniStudent.LANDLINE_NO, alumniStudent.FATHER_NAME, alumniStudent.FATHER_MOBILE_NO
//                    , alumniStudent.FATHER_CNIC, alumniStudent.MOTHER_NAME, alumniStudent.MOTHER_MOBILE_NO, alumniStudent.MOTHER_CNIC, alumniStudent.GUARDIAN_NAME, alumniStudent.GUARDIAN_CNIC, alumniStudent.GUARDIAN_MOBILE_NO
//                    , alumniStudent.SMS_MOBILE_NO_TYPE, alumniStudent.SMS_MOBILE_NO_TYPE_DESC, alumniStudent.SMS_MOBILE_NO, alumniStudent.SMS_MOBILE_NO_CNIC, alumniStudent.KINSHIP_STUDENT_ID, alumniStudent.SIBLING_STUDENT_ID
//                    , alumniStudent.SECTION_ID, alumniStudent.SECTION_NAME, alumniStudent.SECTION_SHORT_NAME, alumniStudent.ROLL_NO, alumniStudent.FEE_ID, alumniStudent.ADMISSION_FEE, alumniStudent.MISC_FEE, alumniStudent.TUTION_FEE
//                    , alumniStudent.TOTAL_FEE, alumniStudent.ADMISSION_DISCOUNT, alumniStudent.MISC_DISCOUNT, alumniStudent.TUTION_DISCOUNT, alumniStudent.TOTAL_DISCOUNT, alumniStudent.PAYABLE_ADMISSION_FEE, alumniStudent.PAYABLE_MISC_FEE
//                    , alumniStudent.PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_ADMISSION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_FEE, alumniStudent.TOTAL_PAYABLE_TUTION_MISC_FEE, alumniStudent.STRUCKOFF_FLAG, alumniStudent.STRUCKOFF_BY
//                    , alumniStudent.STRUCKOFF_DATE, alumniStudent.PROMOTE_FLAG, alumniStudent.PROMOTE_BY, alumniStudent.PROMOTE_DATE, alumniStudent.PASSOUT_FLAG, alumniStudent.PASSOUT_BY, alumniStudent.PASSOUT_DATE, alumniStudent.LEFT_FLAG
//                    , alumniStudent.LEFT_BY, alumniStudent.LEFT_DATE, alumniStudent.DROPOFF_FLAG, alumniStudent.DROPOFF_DATE, alumniStudent.DROPOFF_BY, alumniStudent.TRANSPORT_STOP_ID, alumniStudent.TRANSPORT_STOP_AMOUNT, alumniStudent.TRANSPORT_STOP_DATE
//                    , alumniStudent.TRANSPORT_DISCOUNT, alumniStudent.TRANSPORT_EXTRA_AMT, alumniStudent.PAYABLE_TRANSPORT_AMOUNT, alumniStudent.COUNTRY_ID, alumniStudent.COUNTRY_DESC, alumniStudent.PROVINCE_ID
//                    , alumniStudent.PROVINCE_DESC, alumniStudent.CITY_DESC, alumniStudent.LOCATION_DESC, alumniStudent.LEVEL_ID, alumniStudent.LEVEL_NAME, alumniStudent.LEVEL_SHORT_NAME, alumniStudent.CATEGORY_ID
//                    , alumniStudent.CATEGORY_NAME, alumniStudent.CATEGORY_SHORT_NAME, alumniStudent.GRP_ID, alumniStudent.GRP_NAME, alumniStudent.GRP_SHORT_NAME, alumniStudent.PROGRAM_ID_1, alumniStudent.PROGRAM_NAME, alumniStudent.PROGRAM_SHORT_NAME
//                    , alumniStudent.PROGRAM_TENURE, alumniStudent.PROGRAM_LINE_ID, alumniStudent.PROGRAM_LINE_NAME, alumniStudent.PROGRAM_LINE_SHORT_NAME, alumniStudent.REFERENCE_ID, alumniStudent.REFERENCE_SOURCE, alumniStudent.CMP_REFERENCE
//                    , alumniStudent.CMP_REFERENCE_DETAIL, alumniStudent.PRODUCT_SALE_FLAG, alumniStudent.PRODUCT_ID, alumniStudent.PRODUCT_PRICE, alumniStudent.MATURE_FLAG, alumniStudent.MATURE_DATE, alumniStudent.REMARKS
//                    , alumniStudent.XQUALIFICATION, alumniStudent.XINSTITUTE_NAME, alumniStudent.XDEGREE_YEAR, alumniStudent.XROLLNO, alumniStudent.XTOTAL_MARKS, alumniStudent.XOBTAINED_MARKS, alumniStudent.XGRADE_ID, alumniStudent.XGRADE_DESC
//                    , alumniStudent.ACADEMIC_PERIOD, alumniStudent.INSTALLMENT_FLAG_DATETIME, alumniStudent.INSTALLMENT_FLAG, alumniStudent.FIRST_INS_PAID_FLAG_DATETIME, alumniStudent.FIRST_INS_PAID_FLAG, alumniStudent.INSTALLMENT_REVISE_FLAG
//                    , alumniStudent.UCODE, alumniStudent.ENT_DATE, alumniStudent.LAST_UPDATE_BY, alumniStudent.LAST_UPDATE_DATE, alumniStudent.ACTIVE_FLAG, alumniStudent.PROGRAM_ID_2, alumniStudent.PROGRAM_NAME_1, alumniStudent.PROGRAM_SHORT_NAME_1
//                    , alumniStudent.PROGRAM_TENURE_1, alumniStudent.GRP_ID_1, alumniStudent.UCODE_1, alumniStudent.ENT_DATE_1, alumniStudent.LAST_UPDATE_BY_1, alumniStudent.LAST_UPDATE_DATE_1, alumniStudent.ACTIVE_FLAG_1
//                    , alumniStudent.PROGRAM_ID_3, alumniStudent.PROGRAM_LINE_ID_1, alumniStudent.PROGRAM_LINE_NAME_1, alumniStudent.PROGRAM_LINE_SHORT_NAME_1, alumniStudent.GENDER_ID, alumniStudent.SHIFT_ID_1
//                    , alumniStudent.UCODE_2, alumniStudent.ENT_DATE_2, alumniStudent.LAST_UPDATE_BY_2, alumniStudent.LAST_UPDATE_DATE_2, alumniStudent.ACTIVE_FLAG_2, alumniStudent.ReferralInstitute, alumniStudent.ReferralPersonName
//                    , alumniStudent.ReferralCommission, alumniStudent.MatricRollNumber, alumniStudent.PresentAddressCityID, alumniStudent.PresentAddressAreaID, alumniStudent.PRESENT_ADDRESS, alumniStudent.PermanentAddressCityID, alumniStudent.PermanentAddressAreaID
//                    , alumniStudent.PERMANENT_ADDRESS, alumniStudent.BoardRegisterationNumber, alumniStudent.SectionBatchID, alumniStudent.Class_Title, alumniStudent.SectionBatchTitle, alumniStudent.RollNumber
//                    );
//                }

//            }
//        }
//    }
//    else
//    {
//        var user = new ApplicationUser() { UserName = model.Email, Email = model.Email };
//        IdentityResult result = await UserManager.CreateAsync(user, model.Password);
//        if (!result.Succeeded)
//        {
//            return "-1";
//        }

//        UserDT.Rows.Add(
//        user.Id, model.StudentID, model.FirstName, model.LastName, model.FullName,
//        model.presentAddressObj.PresentAddressCountryID, model.presentAddressObj.PresentAddressCountryTitle, model.presentAddressObj.PresentAddressStateID, model.presentAddressObj.PresentAddressStateTitle,
//        model.presentAddressObj.PresentAddressCityID, model.presentAddressObj.PresentAddressCityTitle, model.presentAddressObj.PresentAddressAreaID, model.presentAddressObj.PresentAddressAreaTitle, model.presentAddressObj.PresentStreetAddress,
//        model.permanentAddressObj.PermanentAddressCountryID, model.permanentAddressObj.PermanentAddressCountryTitle, model.permanentAddressObj.PermanentAddressStateID, model.permanentAddressObj.PermanentAddressStateTitle,
//        model.permanentAddressObj.PermanentAddressCityID, model.permanentAddressObj.PermanentAddressCityTitle, model.permanentAddressObj.PermanentAddressAreaID, model.permanentAddressObj.PermanentAddressAreaTitle, model.permanentAddressObj.PermanentStreetAddress,
//        0, model.ContactNumber, model.ContactNumber2, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//        model.UserAddedBy);
//    }
//    var UserDetailsList = new SqlParameter("@UsersDetails", SqlDbType.Structured);
//    UserDetailsList.TypeName = "dbo._USERS_";
//    UserDetailsList.Value = UserDT;

//    var AlumniUserDetailsList = new SqlParameter("@AlumniUserDetails", SqlDbType.Structured);
//    AlumniUserDetailsList.TypeName = "dbo.ALUMNI_STUDENTS";
//    AlumniUserDetailsList.Value = AlumniDT;

//    using (Entities entities2 = new Entities())
//    {
//        string command = "";
//        if (UserDT.Rows.Count > 0)
//        {
//            command = "EXEC USERS_ADD_USER_BY_USER_TYPE_ID @UsersDetails";
//            entities2.Database.ExecuteSqlCommand(command, UserDetailsList);
//        }

//        if (AlumniDT.Rows.Count > 0)
//        {
//            command = "EXEC USERS_ADD_ALUMNI_STUDENTS @AlumniUserDetails";
//            entities2.Database.ExecuteSqlCommand(command, AlumniUserDetailsList);
//        }

//    }
//    UserDT.Clear();
//    UserDT.Dispose();
//    AlumniDT.Clear();
//    AlumniDT.Dispose();
//    return "DONE";
//}



//// POST api/Account/RegisterBulkUsers
//[AllowAnonymous]
//[Route("RegisterBulkUsers")]
//public async Task<string> RegisterBulkUsers(AccountUserHelper.UserProfile model)
//{
//    DataTable UserDT = new DataTable();
//    DataTable AlumniDT = new DataTable();

//    UserDT.Columns.AddRange(new DataColumn[]
//        {
//            new DataColumn("AspNetUserID",typeof(string)),new DataColumn("StudentID",typeof(long)),new DataColumn("FirstName",typeof(string)),new DataColumn("LastName",typeof(string)),new DataColumn("FullName",typeof(string)),
//            new DataColumn("PresentAddressCountryID",typeof(int)),new DataColumn("PresentAddressCountryTitle",typeof(string)),
//            new DataColumn("PresentAddressStateID",typeof(int)),new DataColumn("PresentAddressStateTitle",typeof(string)),
//            new DataColumn("PresentAddressCityID",typeof(int)),new DataColumn("PresentAddressCityTitle",typeof(string)),
//            new DataColumn("PresentAddressAreaID",typeof(int)),new DataColumn("PresentAddressAreaTitle",typeof(string)),
//            new DataColumn("PresentStreetAddress",typeof(string)),
//            new DataColumn("PermanentAddressCountryID",typeof(int)),new DataColumn("PermanentAddressCountryTitle",typeof(string)),
//            new DataColumn("PermanentAddressStateID",typeof(int)),new DataColumn("PermanentAddressStateTitle",typeof(string)),
//            new DataColumn("PermanentAddressCityID",typeof(int)),new DataColumn("PermanentAddressCityTitle",typeof(string)),
//            new DataColumn("PermanentAddressAreaID",typeof(int)),new DataColumn("PermanentAddressAreaTitle",typeof(string)),
//            new DataColumn("PermanentStreetAddress",typeof(string)),
//            new DataColumn("ProfileCompletionPercentage",typeof(float)),new DataColumn("ContactNumber",typeof(string)),new DataColumn("ContactNumber2",typeof(string)),
//            new DataColumn("InstituteID",typeof(int)),new DataColumn("UserTypeID",typeof(int)),new DataColumn("UserTypeTitle",typeof(string)),new DataColumn("UserAddedBy",typeof(string))
//        }
//        );

//    AlumniDT.Columns.AddRange(new DataColumn[]
//        {
//            new DataColumn("UserID  ",typeof(string)),
//            new DataColumn("FirstName",typeof(string) ),
//            new DataColumn("LastName",typeof(string)),
//            new DataColumn("Surname ",typeof(string)),
//            new DataColumn("DOB" ,typeof(DateTime)),
//            new DataColumn("GenderID    ",typeof(int)),
//            new DataColumn("DisplayPicture  ",typeof(string)),
//            new DataColumn("AddedDateTime   ",typeof(DateTime) ),
//            new DataColumn("Status  ",typeof(bool)   ),
//            new DataColumn("PROGRAM_ID  ",typeof(float)        ),
//            new DataColumn("TRNNO   ",typeof(float) ),
//            new DataColumn("TRNDATE ",typeof(string)    ),
//            new DataColumn("STUDENT_ID  ",typeof(float)        ),
//            new DataColumn("FORM_NO ",typeof(string)  ),
//            new DataColumn("AYID    ",typeof(float)          ),
//            new DataColumn("AY_DESC ",typeof(string)  ),
//            new DataColumn("CAMPAIGN_ID ",typeof(float)      ),
//            new DataColumn("CAMPAIGN_NAME   ",typeof(string)       ),
//            new DataColumn("CAMPAIGN_SHORT_NAME ",typeof(string)   ),
//            new DataColumn("CMPCODE ",typeof(float)          ),
//            new DataColumn("CMPNAME ",typeof(string)  ),
//            new DataColumn("CMP_SHORT_NAME  ",typeof(string)       ),
//            new DataColumn("SEGCODE ",typeof(float)          ),
//            new DataColumn("SEGNAME ",typeof(string)  ),
//            new DataColumn("SEG_SHORT_NAME  ",typeof(string)       ),
//            new DataColumn("ACCOUNT_NO  ",typeof(string)           ),
//            new DataColumn("FYID    ",typeof(float)          ),
//            new DataColumn("INQ_TYPE    ",typeof(float)      ),
//            new DataColumn("INQ_TYPE_DESC   ",typeof(string)       ),
//            new DataColumn("INQUIRY_TYPE    ",typeof(string)       ),
//            new DataColumn("INQUIRY_TYPE_DESC   ",typeof(string)   ),
//            new DataColumn("ADMISSION_TYPE  ",typeof(float)  ),
//            new DataColumn("ADMISSION_TYPE_DESC ",typeof(string)   ),
//            new DataColumn("PRINCIPAL_VERIFY    ",typeof(float)           ),
//            new DataColumn("PRINCIPAL_VERIFY_DATE   ",typeof(string)           ),
//            new DataColumn("SHIFT_ID    ",typeof(string)          ),
//            new DataColumn("SHIFT_DESC  ",typeof(string)          ),
//            new DataColumn("PART    ",typeof(float)         ),
//            new DataColumn("PRE_FLAG    ",typeof(float)     ),
//            new DataColumn("PRE_FLAG_DATE   ",typeof(string)      ),
//            new DataColumn("PRE_FLAG_UCODE  ",typeof(string)      ),
//            new DataColumn("HEIGHT  ",typeof(string) ),
//            new DataColumn("WAIST   ",typeof(string) ),
//            new DataColumn("FIRST_NAME  ",typeof(string)        ),
//            new DataColumn("LAST_NAME   ",typeof(string)        ),
//            new DataColumn("FULL_NAME   ",typeof(string)        ),
//            new DataColumn("DOB1    ",typeof(string)            ),
//            new DataColumn("GENDER  ",typeof(string)            ),
//            new DataColumn("GENDER_DESC ",typeof(string)        ),
//            new DataColumn("FORMB_CNIC  ",typeof(string)        ),
//            new DataColumn("EMAIL_ADDRESS   ",typeof(string)    ),
//            new DataColumn("PIC_PATH    ",typeof(string)        ),
//            new DataColumn("MOBILE_NO   ",typeof(string)        ),
//            new DataColumn("LANDLINE_NO ",typeof(string)        ),
//            new DataColumn("FATHER_NAME ",typeof(string)        ),
//            new DataColumn("FATHER_MOBILE_NO    ",typeof(string)),
//            new DataColumn("FATHER_CNIC ",typeof(string)        ),
//            new DataColumn("MOTHER_NAME ",typeof(string)        ),
//            new DataColumn("MOTHER_MOBILE_NO    ",typeof(string)),
//            new DataColumn("MOTHER_CNIC ",typeof(string)        ),
//            new DataColumn("GUARDIAN_NAME   ",typeof(string)    ),
//            new DataColumn("GUARDIAN_CNIC   ",typeof(string)    ),
//            new DataColumn("GUARDIAN_MOBILE_NO  ",typeof(string)),
//            new DataColumn("SMS_MOBILE_NO_TYPE  ",typeof(string)),
//            new DataColumn("SMS_MOBILE_NO_TYPE_DESC ",typeof(string)),
//            new DataColumn("SMS_MOBILE_NO   ",typeof(string)    ),
//            new DataColumn("SMS_MOBILE_NO_CNIC  ",typeof(string)),
//            new DataColumn("KINSHIP_STUDENT_ID  ",typeof(string)),
//            new DataColumn("SIBLING_STUDENT_ID  ",typeof(string)),
//            new DataColumn("SECTION_ID  ",typeof(float) ),
//            new DataColumn("SECTION_NAME    ",typeof(string)                   ),
//            new DataColumn("SECTION_SHORT_NAME  ",typeof(string)               ),
//            new DataColumn("ROLL_NO ",typeof(float)                        ),
//            new DataColumn("FEE_ID  ",typeof(float)                        ),
//            new DataColumn("ADMISSION_FEE   ",typeof(float)                ),
//            new DataColumn("MISC_FEE    ",typeof(float)                    ),
//            new DataColumn("TUTION_FEE  ",typeof(float)                    ),
//            new DataColumn("TOTAL_FEE   ",typeof(float)                    ),
//            new DataColumn("ADMISSION_DISCOUNT  ",typeof(float)            ),
//            new DataColumn("MISC_DISCOUNT   ",typeof(float)                ),
//            new DataColumn("TUTION_DISCOUNT ",typeof(float)                ),
//            new DataColumn("TOTAL_DISCOUNT  ",typeof(float)                ),
//            new DataColumn("PAYABLE_ADMISSION_FEE   ",typeof(float)        ),
//            new DataColumn("PAYABLE_MISC_FEE    ",typeof(float)            ),
//            new DataColumn("PAYABLE_TUTION_FEE  ",typeof(float)            ),
//            new DataColumn("TOTAL_PAYABLE_ADMISSION_FEE ",typeof(float)    ),
//            new DataColumn("TOTAL_PAYABLE_TUTION_FEE    ",typeof(float)    ),
//            new DataColumn("TOTAL_PAYABLE_TUTION_MISC_FEE   ",typeof(float)),
//            new DataColumn("STRUCKOFF_FLAG  ",typeof(bool)                             ),
//            new DataColumn("STRUCKOFF_BY    ",typeof(string)                   ),
//            new DataColumn("STRUCKOFF_DATE  ",typeof(string)                   ),
//            new DataColumn("PROMOTE_FLAG    ",typeof(bool)                             ),
//            new DataColumn("PROMOTE_BY  ",typeof(float)                               ),
//            new DataColumn("PROMOTE_DATE    ",typeof(string)                   ),
//            new DataColumn("PASSOUT_FLAG    ",typeof(bool)                             ),
//            new DataColumn("PASSOUT_BY  ",typeof(string)                       ),
//            new DataColumn("PASSOUT_DATE    ",typeof(string)                   ),
//            new DataColumn("LEFT_FLAG   ",typeof(bool)                                 ),
//            new DataColumn("LEFT_BY ",typeof(string)                           ),
//            new DataColumn("LEFT_DATE   ",typeof(string)                       ),
//            new DataColumn("DROPOFF_FLAG    ",typeof(bool)                             ),
//            new DataColumn("DROPOFF_DATE    ",typeof(string)                   ),
//            new DataColumn("DROPOFF_BY  ",typeof(string)                       ),
//            new DataColumn("TRANSPORT_STOP_ID   ",typeof(string)               ),
//            new DataColumn("TRANSPORT_STOP_AMOUNT   ",typeof(float)                   ),
//            new DataColumn("TRANSPORT_STOP_DATE ",typeof(string)               ),
//            new DataColumn("TRANSPORT_DISCOUNT  ",typeof(string)               ),
//            new DataColumn("TRANSPORT_EXTRA_AMT ",typeof(string)               ),
//            new DataColumn("PAYABLE_TRANSPORT_AMOUNT    ",typeof(float)               ),
//            new DataColumn("COUNTRY_ID  ",typeof(float)                               ),
//            new DataColumn("COUNTRY_DESC    ",typeof(string)                   ),
//            new DataColumn("PROVINCE_ID ",typeof(float)                               ),
//            new DataColumn("PROVINCE_DESC   ",typeof(string)                   ),
//            new DataColumn("CITY_DESC   ",typeof(string)                       ),
//            new DataColumn("LOCATION_DESC   ",typeof(string)                   ),
//            new DataColumn("LEVEL_ID    ",typeof(float)                               ),
//            new DataColumn("LEVEL_NAME  ",typeof(string)                       ),
//            new DataColumn("LEVEL_SHORT_NAME    ",typeof(string)               ),
//            new DataColumn("CATEGORY_ID ",typeof(float)                               ),
//            new DataColumn("CATEGORY_NAME   ",typeof(string)                   ),
//            new DataColumn("CATEGORY_SHORT_NAME ",typeof(string)               ),
//            new DataColumn("GRP_ID  ",typeof(float)                                   ),
//            new DataColumn("GRP_NAME    ",typeof(string)                       ),
//            new DataColumn("GRP_SHORT_NAME  ",typeof(string)                   ),
//            new DataColumn("PROGRAM_ID_1    ",typeof(float)                           ),
//            new DataColumn("PROGRAM_NAME    ",typeof(string)                   ),
//            new DataColumn("PROGRAM_SHORT_NAME  ",typeof(string)               ),
//            new DataColumn("PROGRAM_TENURE  ",typeof(float)                           ),
//            new DataColumn("PROGRAM_LINE_ID ",typeof(float)                           ),
//            new DataColumn("PROGRAM_LINE_NAME   ",typeof(string)               ),
//            new DataColumn("PROGRAM_LINE_SHORT_NAME ",typeof(string)           ),
//            new DataColumn("REFERENCE_ID    ",typeof(string)                   ),
//            new DataColumn("REFERENCE_SOURCE    ",typeof(string)               ),
//            new DataColumn("CMP_REFERENCE   ",typeof(string)                   ),
//            new DataColumn("CMP_REFERENCE_DETAIL    ",typeof(string)           ),
//            new DataColumn("PRODUCT_SALE_FLAG   ",typeof(float)                       ),
//            new DataColumn("PRODUCT_ID  ",typeof(string)                       ),
//            new DataColumn("PRODUCT_PRICE   ",typeof(string)                   ),
//            new DataColumn("MATURE_FLAG ",typeof(float)                               ),
//            new DataColumn("MATURE_DATE ",typeof(string)                       ),
//            new DataColumn("REMARKS ",typeof(string)                           ),
//            new DataColumn("XQUALIFICATION  ",typeof(string)                   ),
//            new DataColumn("XINSTITUTE_NAME ",typeof(string)                   ),
//            new DataColumn("XDEGREE_YEAR    ",typeof(string)                   ),
//            new DataColumn("XROLLNO ",typeof(string)                           ),
//            new DataColumn("XTOTAL_MARKS    ",typeof(string)                   ),
//            new DataColumn("XOBTAINED_MARKS ",typeof(string)                   ),
//            new DataColumn("XGRADE_ID   ",typeof(string)                       ),
//            new DataColumn("XGRADE_DESC ",typeof(string)                       ),
//            new DataColumn("ACADEMIC_PERIOD ",typeof(float)                           ),
//            new DataColumn("INSTALLMENT_FLAG_DATETIME   ",typeof(DateTime)            ),
//            new DataColumn("INSTALLMENT_FLAG    ",typeof(float)                       ),
//            new DataColumn("FIRST_INS_PAID_FLAG_DATETIME    ",typeof(DateTime)        ),
//            new DataColumn("FIRST_INS_PAID_FLAG ",typeof(float)                       ),
//            new DataColumn("INSTALLMENT_REVISE_FLAG ",typeof(float)                   ),
//            new DataColumn("UCODE   ",typeof(float)                                   ),
//            new DataColumn("ENT_DATE    ",typeof(string)                       ),
//            new DataColumn("LAST_UPDATE_BY  ",typeof(string)                   ),
//            new DataColumn("LAST_UPDATE_DATE    ",typeof(string)               ),
//            new DataColumn("ACTIVE_FLAG ",typeof(float)                               ),
//            new DataColumn("PROGRAM_ID_2    ",typeof(float)                           ),
//            new DataColumn("PROGRAM_NAME_1  ",typeof(string)                   ),
//            new DataColumn("PROGRAM_SHORT_NAME_1    ",typeof(string)           ),
//            new DataColumn("PROGRAM_TENURE_1    ",typeof(float)                       ),
//            new DataColumn("GRP_ID_1    ",typeof(float)                               ),
//            new DataColumn("UCODE_1 ",typeof(float)                                   ),
//            new DataColumn("ENT_DATE_1  ",typeof(string)                       ),
//            new DataColumn("LAST_UPDATE_BY_1    ",typeof(string)               ),
//            new DataColumn("LAST_UPDATE_DATE_1  ",typeof(string)               ),
//            new DataColumn("ACTIVE_FLAG_1   ",typeof(float)                           ),
//            new DataColumn("PROGRAM_ID_3    ",typeof(float)                           ),
//            new DataColumn("PROGRAM_LINE_ID_1   ",typeof(float)                       ),
//            new DataColumn("PROGRAM_LINE_NAME_1 ",typeof(string)               ),
//            new DataColumn("PROGRAM_LINE_SHORT_NAME_1   ",typeof(string)       ),
//            new DataColumn("GENDER_ID   ",typeof(float)                               ),
//            new DataColumn("SHIFT_ID_1  ",typeof(float)                               ),
//            new DataColumn("UCODE_2 ",typeof(float)                                   ),
//            new DataColumn("ENT_DATE_2  ",typeof(string)                       ),
//            new DataColumn("LAST_UPDATE_BY_2    ",typeof(string)               ),
//            new DataColumn("LAST_UPDATE_DATE_2  ",typeof(string)               ),
//            new DataColumn("ACTIVE_FLAG_2   ",typeof(float)                           ),
//            new DataColumn("ReferralInstitute   ",typeof(string)                ),
//            new DataColumn("ReferralPersonName  ",typeof(string)                ),
//            new DataColumn("ReferralCommission  ",typeof(decimal)                       ),
//            new DataColumn("MatricRollNumber    ",typeof(int)                         ),
//            new DataColumn("PresentAddressCityID    ",typeof(int)                     ),
//            new DataColumn("PresentAddressAreaID    ",typeof(int)                     ),
//            new DataColumn("PRESENT_ADDRESS ",typeof(string)                   ),
//            new DataColumn("PermanentAddressCityID  ",typeof(int)                     ),
//            new DataColumn("PermanentAddressAreaID  ",typeof(int)                     ),
//            new DataColumn("PERMANENT_ADDRESS   ",typeof(string)               ),
//            new DataColumn("BoardRegisterationNumber    ",typeof(string)        ),
//            new DataColumn("SectionBatchID  ",typeof(long)                          ),
//            new DataColumn("[Class Title]   ",typeof(string)                   ),
//            new DataColumn("SectionBatchTitle   ",typeof(string)                ),
//            new DataColumn("RollNumber  ",typeof(string)                        )
//        }
//        );

//    if (!ModelState.IsValid)
//    {
//        return "-1";
//    }
//    if (model.isFromInstitute == true)
//    {
//        if (model.AlumniStudentsList == null)
//        {
//            using (Entities entities = new Entities())
//            {
//                model.AlumniStudentsList = entities.USERS_GET_ALUMNI_STUDENTS(model.CmpCode, model.SegCode).ToList<USERS_GET_ALUMNI_STUDENTS_Result>();
//            }
//        }
//        if (model.AlumniStudentsList.Count > 0)
//        {
//            foreach (var alumniStudent in model.AlumniStudentsList)
//            {
//                string AspEmail = model.InstituteID.ToString() + alumniStudent.STUDENT_ID.ToString() + "@alumni.com";
//                var user = new ApplicationUser() { UserName = AspEmail, Email = AspEmail };
//                IdentityResult result = await UserManager.CreateAsync(user, "iuytrewq");
//                if (!result.Succeeded)
//                {
//                    return "-1";
//                }

//                UserDT.Rows.Add(
//                user.Id, alumniStudent.StudentID, alumniStudent.FIRST_NAME, alumniStudent.LAST_NAME, alumniStudent.FULL_NAME,
//                alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
//                alumniStudent.PresentAddressCityID, null, alumniStudent.PresentAddressAreaID, null, alumniStudent.PRESENT_ADDRESS,
//                alumniStudent.COUNTRY_ID, null, alumniStudent.PROVINCE_ID, null,
//                alumniStudent.PermanentAddressCityID, null, alumniStudent.PermanentAddressAreaID, null, alumniStudent.PERMANENT_ADDRESS,
//                0, alumniStudent.MOBILE_NO, alumniStudent.SMS_MOBILE_NO, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//                model.UserAddedBy);

//                AlumniDT.Rows.Add(
//                alumniStudent.UserID,alumniStudent.FirstName,alumniStudent.LastName,alumniStudent.Surname,alumniStudent.DOB
//                ,alumniStudent.GenderID,alumniStudent.DisplayPicture,alumniStudent.AddedDateTime,alumniStudent.Status,alumniStudent.PROGRAM_ID,alumniStudent.TRNNO,alumniStudent.TRNDATE
//                ,alumniStudent.STUDENT_ID,alumniStudent.FORM_NO,alumniStudent.AYID,alumniStudent.AY_DESC,alumniStudent.CAMPAIGN_ID,alumniStudent.CAMPAIGN_NAME,alumniStudent.CAMPAIGN_SHORT_NAME
//                ,alumniStudent.CMPCODE,alumniStudent.CMPNAME,alumniStudent.CMP_SHORT_NAME,alumniStudent.SEGCODE,alumniStudent.SEGNAME,alumniStudent.SEG_SHORT_NAME,alumniStudent.ACCOUNT_NO
//                ,alumniStudent.FYID,alumniStudent.INQ_TYPE,alumniStudent.INQ_TYPE_DESC,alumniStudent.INQUIRY_TYPE,alumniStudent.INQUIRY_TYPE_DESC,alumniStudent.ADMISSION_TYPE,alumniStudent.ADMISSION_TYPE_DESC
//                ,alumniStudent.PRINCIPAL_VERIFY,alumniStudent.PRINCIPAL_VERIFY_DATE,alumniStudent.SHIFT_ID,alumniStudent.SHIFT_DESC,alumniStudent.PART,alumniStudent.PRE_FLAG,alumniStudent.PRE_FLAG_DATE
//                ,alumniStudent.PRE_FLAG_UCODE,alumniStudent.HEIGHT,alumniStudent.WAIST,alumniStudent.FIRST_NAME,alumniStudent.LAST_NAME,alumniStudent.FULL_NAME,alumniStudent.DOB1,alumniStudent.GENDER
//                ,alumniStudent.GENDER_DESC,alumniStudent.FORMB_CNIC,alumniStudent.EMAIL_ADDRESS,alumniStudent.PIC_PATH,alumniStudent.MOBILE_NO,alumniStudent.LANDLINE_NO,alumniStudent.FATHER_NAME,alumniStudent.FATHER_MOBILE_NO
//                ,alumniStudent.FATHER_CNIC,alumniStudent.MOTHER_NAME,alumniStudent.MOTHER_MOBILE_NO,alumniStudent.MOTHER_CNIC,alumniStudent.GUARDIAN_NAME,alumniStudent.GUARDIAN_CNIC,alumniStudent.GUARDIAN_MOBILE_NO
//                ,alumniStudent.SMS_MOBILE_NO_TYPE,alumniStudent.SMS_MOBILE_NO_TYPE_DESC,alumniStudent.SMS_MOBILE_NO,alumniStudent.SMS_MOBILE_NO_CNIC,alumniStudent.KINSHIP_STUDENT_ID,alumniStudent.SIBLING_STUDENT_ID
//                ,alumniStudent.SECTION_ID,alumniStudent.SECTION_NAME,alumniStudent.SECTION_SHORT_NAME,alumniStudent.ROLL_NO,alumniStudent.FEE_ID,alumniStudent.ADMISSION_FEE,alumniStudent.MISC_FEE,alumniStudent.TUTION_FEE
//                ,alumniStudent.TOTAL_FEE,alumniStudent.ADMISSION_DISCOUNT,alumniStudent.MISC_DISCOUNT,alumniStudent.TUTION_DISCOUNT,alumniStudent.TOTAL_DISCOUNT,alumniStudent.PAYABLE_ADMISSION_FEE,alumniStudent.PAYABLE_MISC_FEE
//                ,alumniStudent.PAYABLE_TUTION_FEE,alumniStudent.TOTAL_PAYABLE_ADMISSION_FEE,alumniStudent.TOTAL_PAYABLE_TUTION_FEE,alumniStudent.TOTAL_PAYABLE_TUTION_MISC_FEE,alumniStudent.STRUCKOFF_FLAG,alumniStudent.STRUCKOFF_BY
//                ,alumniStudent.STRUCKOFF_DATE,alumniStudent.PROMOTE_FLAG,alumniStudent.PROMOTE_BY,alumniStudent.PROMOTE_DATE,alumniStudent.PASSOUT_FLAG,alumniStudent.PASSOUT_BY,alumniStudent.PASSOUT_DATE,alumniStudent.LEFT_FLAG
//                ,alumniStudent.LEFT_BY,alumniStudent.LEFT_DATE,alumniStudent.DROPOFF_FLAG,alumniStudent.DROPOFF_DATE,alumniStudent.DROPOFF_BY,alumniStudent.TRANSPORT_STOP_ID,alumniStudent.TRANSPORT_STOP_AMOUNT,alumniStudent.TRANSPORT_STOP_DATE
//                ,alumniStudent.TRANSPORT_DISCOUNT,alumniStudent.TRANSPORT_EXTRA_AMT,alumniStudent.PAYABLE_TRANSPORT_AMOUNT,alumniStudent.COUNTRY_ID,alumniStudent.COUNTRY_DESC,alumniStudent.PROVINCE_ID
//                ,alumniStudent.PROVINCE_DESC,alumniStudent.CITY_DESC,alumniStudent.LOCATION_DESC,alumniStudent.LEVEL_ID,alumniStudent.LEVEL_NAME,alumniStudent.LEVEL_SHORT_NAME,alumniStudent.CATEGORY_ID
//                ,alumniStudent.CATEGORY_NAME,alumniStudent.CATEGORY_SHORT_NAME,alumniStudent.GRP_ID,alumniStudent.GRP_NAME,alumniStudent.GRP_SHORT_NAME,alumniStudent.PROGRAM_ID_1,alumniStudent.PROGRAM_NAME,alumniStudent.PROGRAM_SHORT_NAME
//                ,alumniStudent.PROGRAM_TENURE,alumniStudent.PROGRAM_LINE_ID,alumniStudent.PROGRAM_LINE_NAME,alumniStudent.PROGRAM_LINE_SHORT_NAME,alumniStudent.REFERENCE_ID,alumniStudent.REFERENCE_SOURCE,alumniStudent.CMP_REFERENCE
//                ,alumniStudent.CMP_REFERENCE_DETAIL,alumniStudent.PRODUCT_SALE_FLAG,alumniStudent.PRODUCT_ID,alumniStudent.PRODUCT_PRICE,alumniStudent.MATURE_FLAG,alumniStudent.MATURE_DATE,alumniStudent.REMARKS
//                ,alumniStudent.XQUALIFICATION,alumniStudent.XINSTITUTE_NAME,alumniStudent.XDEGREE_YEAR,alumniStudent.XROLLNO,alumniStudent.XTOTAL_MARKS,alumniStudent.XOBTAINED_MARKS,alumniStudent.XGRADE_ID,alumniStudent.XGRADE_DESC
//                ,alumniStudent.ACADEMIC_PERIOD,alumniStudent.INSTALLMENT_FLAG_DATETIME,alumniStudent.INSTALLMENT_FLAG,alumniStudent.FIRST_INS_PAID_FLAG_DATETIME,alumniStudent.FIRST_INS_PAID_FLAG,alumniStudent.INSTALLMENT_REVISE_FLAG
//                ,alumniStudent.UCODE,alumniStudent.ENT_DATE,alumniStudent.LAST_UPDATE_BY,alumniStudent.LAST_UPDATE_DATE,alumniStudent.ACTIVE_FLAG,alumniStudent.PROGRAM_ID_2,alumniStudent.PROGRAM_NAME_1,alumniStudent.PROGRAM_SHORT_NAME_1
//                ,alumniStudent.PROGRAM_TENURE_1,alumniStudent.GRP_ID_1,alumniStudent.UCODE_1,alumniStudent.ENT_DATE_1,alumniStudent.LAST_UPDATE_BY_1,alumniStudent.LAST_UPDATE_DATE_1,alumniStudent.ACTIVE_FLAG_1
//                ,alumniStudent.PROGRAM_ID_3,alumniStudent.PROGRAM_LINE_ID_1,alumniStudent.PROGRAM_LINE_NAME_1,alumniStudent.PROGRAM_LINE_SHORT_NAME_1,alumniStudent.GENDER_ID,alumniStudent.SHIFT_ID_1
//                ,alumniStudent.UCODE_2,alumniStudent.ENT_DATE_2,alumniStudent.LAST_UPDATE_BY_2,alumniStudent.LAST_UPDATE_DATE_2,alumniStudent.ACTIVE_FLAG_2,alumniStudent.ReferralInstitute,alumniStudent.ReferralPersonName
//                ,alumniStudent.ReferralCommission,alumniStudent.MatricRollNumber,alumniStudent.PresentAddressCityID,alumniStudent.PresentAddressAreaID,alumniStudent.PRESENT_ADDRESS,alumniStudent.PermanentAddressCityID,alumniStudent.PermanentAddressAreaID
//                ,alumniStudent.PERMANENT_ADDRESS,alumniStudent.BoardRegisterationNumber,alumniStudent.SectionBatchID,alumniStudent.Class_Title,alumniStudent.SectionBatchTitle, alumniStudent.RollNumber
//                );
//            }
//        }
//    }
//    else
//    {
//        var user = new ApplicationUser() { UserName = model.Email, Email = model.Email };
//        IdentityResult result = await UserManager.CreateAsync(user, model.Password);
//        if (!result.Succeeded)
//        {
//            return "-1";
//        }

//        UserDT.Rows.Add(
//        user.Id, model.StudentID, model.FirstName, model.LastName, model.FullName,
//        model.presentAddressObj.PresentAddressCountryID, model.presentAddressObj.PresentAddressCountryTitle, model.presentAddressObj.PresentAddressStateID, model.presentAddressObj.PresentAddressStateTitle,
//        model.presentAddressObj.PresentAddressCityID, model.presentAddressObj.PresentAddressCityTitle, model.presentAddressObj.PresentAddressAreaID, model.presentAddressObj.PresentAddressAreaTitle, model.presentAddressObj.PresentStreetAddress,
//        model.permanentAddressObj.PermanentAddressCountryID, model.permanentAddressObj.PermanentAddressCountryTitle, model.permanentAddressObj.PermanentAddressStateID, model.permanentAddressObj.PermanentAddressStateTitle,
//        model.permanentAddressObj.PermanentAddressCityID, model.permanentAddressObj.PermanentAddressCityTitle, model.permanentAddressObj.PermanentAddressAreaID, model.permanentAddressObj.PermanentAddressAreaTitle, model.permanentAddressObj.PermanentStreetAddress,
//        0, model.ContactNumber, model.ContactNumber2, model.InstituteID, model.UserTypeID, model.UserTypeTitle,
//        model.UserAddedBy);
//    }
//    var UserDetailsList = new SqlParameter("@UsersDetails", SqlDbType.Structured);
//    UserDetailsList.TypeName = "dbo._USERS_";
//    UserDetailsList.Value = UserDT;

//    var AlumniUserDetailsList = new SqlParameter("@AlumniUserDetails", SqlDbType.Structured);
//    AlumniUserDetailsList.TypeName = "dbo.ALUMNI_STUDENTS_";
//    AlumniUserDetailsList.Value = AlumniDT;

//    using (Entities entities2 = new Entities())
//    {
//        if (UserDT.Rows.Count > 0)
//        {
//            string command2 = "EXEC USERS_ADD_USER_BY_USER_TYPE_ID @UsersDetails";
//            entities2.Database.ExecuteSqlCommand(command2, UserDetailsList);
//        }

//        if (AlumniDT.Rows.Count > 0)
//        {
//            string command3 = "EXEC USERS_ADD_USER_BY_USER_TYPE_ID @AlumniUserDetails";
//            entities2.Database.ExecuteSqlCommand(command3, AlumniUserDetailsList);
//        }

//    }
//    UserDT.Clear();
//    UserDT.Dispose();
//    AlumniDT.Clear();
//    AlumniDT.Dispose();
//    return "DONE";
//}
