using SocialPortal.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;

namespace SocialPortal.BLL
{
    public class AccountUserHelper
    {

        //------------------------USERS AND SUBCATEGORIES AND CAMPUS STRENGTH-----------------------------------------//

        public class AttachmentsHelper
        {
            public static void AddOrEditUserSubCategoryFiles(List<PostFiles> filesList,long? User_SubCategoryID)
            {
                if (filesList != null && filesList.Count > 0)
                {
                    foreach (var file in filesList)
                    {
                        using (Entities e = new Entities())
                        {
                            if (file.User_SubCategoryFileID != null && file.User_SubCategoryFileID != 0)
                            {
                                e.UPDATE_USER_SUBCATEGORY_FILE(file.User_SubCategoryFileID, User_SubCategoryID, file.User_SubCategoryFilename, file.User_SubCategoryFileStatus);  
                            }
                            else if(file.User_SubCategoryFileID == null || file.User_SubCategoryFileID == 0)
                            {
                                e.ADD_USER_SUBCATEGORY_FILE(User_SubCategoryID, file.User_SubCategoryFilename);
                            }
                        } 
                    }
                }
            }
        }

        //--------------------------------------CAMPUS_STRENGTH---------------------------------------------//
        public class CampusStrengthDetails
        {
            public int? CmpCode { get; set; }
            public int? SegCode { get; set; }
            public int? OracleCampaignID { get; set; }
            public int? OracleProgramID { get; set; }
            public int? Part { get; set; }
            public int? ShiftID { get; set; }
            public int? GenderID { get; set; }
            public string SearchQuery { get; set; }
            public int? CategoryID { get; set; }
            public int? StudentID { get; set; }
            public int? ConnectionStatusID { get; set; }
            public int? Pagenumber { get; set; }
            public int? Pagesize { get; set; }
        }

        public class campusStrengthReturnObj : GET_CAMPUS_STRENGTH_Result
        {
            public int? ProfileCompletionPercentage { get; set; }
            public int SchoolAddedCount { get; set; } = 0;
            public int CollegeAddedCount { get; set; } = 0;
            public int UniversityAddedCount { get; set; } = 0;
            public string SchoolName { get; set; }
            public string CollegeName { get; set; }
            public string UniversityName { get; set; }
        }
        

        public class MultiUserSubcategory
        {
            public List<int?> UserIDsList { get; set; }
            public Nullable<int> CategoryID { get; set; }
            public string CategoryTitle { get; set; }
            public Nullable<int> SubCategoryID { get; set; }
            public string SubCategoryTitle { get; set; }
            public string User_SubCategoryDescription { get; set; }
            public Nullable<long> User_SubCategoryTitleID { get; set; }
            public string User_SubCategoryTitle { get; set; }
            public string User_SubCategoryTitleInitials { get; set; }
            public Nullable<long> User_SubCategoryOrganizationID { get; set; }
            public string User_SubCategoryOrganizationName { get; set; }
            public string User_SubCategoryOrganizationNameInitials { get; set; }
            public Nullable<System.DateTime> StartDate { get; set; }
            public Nullable<System.DateTime> EndDate { get; set; }
            public int AdminApprovalStatusID { get; set; }
            public string AdminApprovalStatusTitle { get; set; }
            public string User_SubCategoryAddedBy { get; set; }
        }


        //--------------------------------------USERS---------------------------------------------//
        public class GetUsers
        {
            public int? UserID { get; set; }
            public string AspNetUserID { get; set; }
            public int? UserTypeID { get; set; }
            public int? MinProfileCompletionPercentage { get; set; }
            public int? MaxProfileCompletionPercentage { get; set; }
            public string SearchQuery { get; set; }
            public int? CountryID { get; set; }
            public int? StateID { get; set; }
            public int? AreaID { get; set; }
            public int? CityID { get; set; }
            public bool? Status { get; set; }
            public int? Pagenumber { get; set; }
            public int? Pagesize { get; set; }
            public bool? IsJobSkillsOrAcademicsInfoRequired { get; set; }
        }

        public class PresentAddressObj
        {
            public Nullable<int> PresentAddressCountryID { get; set; }
            public string PresentAddressCountryTitle { get; set; }
            public Nullable<int> PresentAddressStateID { get; set; }
            public string PresentAddressStateTitle { get; set; }
            public Nullable<int> PresentAddressCityID { get; set; }
            public string PresentAddressCityTitle { get; set; }
            public Nullable<int> PresentAddressAreaID { get; set; }
            public string PresentAddressAreaTitle { get; set; }
            public string PresentStreetAddress { get; set; }
        }

        public class PermanentAddressObj
        {
            public Nullable<int> PermanentAddressCountryID { get; set; }
            public string PermanentAddressCountryTitle { get; set; }
            public Nullable<int> PermanentAddressStateID { get; set; }
            public string PermanentAddressStateTitle { get; set; }
            public Nullable<int> PermanentAddressCityID { get; set; }
            public string PermanentAddressCityTitle { get; set; }
            public Nullable<int> PermanentAddressAreaID { get; set; }
            public string PermanentAddressAreaTitle { get; set; }
            public string PermanentStreetAddress { get; set; }
        }

        public class GetUsersDetails
        {
            public int? UserID { get; set; }
            public string AspNetUserID { get; set; }
            public Nullable<long> StudentID { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string FullName { get; set; }
            public Nullable<int> ProfileCompletionPercentage { get; set; }
            public string ContactNumber { get; set; }
            public string ContactNumber2 { get; set; }
            public Nullable<int> InstituteID { get; set; }
            public Nullable<int> UserTypeID { get; set; }
            public string UserTypeTitle { get; set; }
            public string UserAddedBy { get; set; }
            public string UserUpdatedBy { get; set; }
            public bool? UserStatus { get; set; }
            public string Email { get; set; }
            public string UserName { get; set; }
            public PresentAddressObj presentAddressObj { get; set; }
            public PermanentAddressObj permanentAddressObj { get; set; }
            public string UserImageName { get; set; }
            public int? ConnectionStatusID { get; set; }
            public string ConnectionStatus { get; set; }
            public string ConnectionRemarks { get; set; }
            public string ConnectionEmail { get; set; }
            public string ConnectionContactNumber { get; set; }

            //STUDENTS INFO
            public Nullable<double> STUDENT_ID { get; set; }
            public string GENDER { get; set; }
            public string FORMB_CNIC { get; set; }
            public string EMAIL_ADDRESS { get; set; }
            public string FATHER_NAME { get; set; }
            public string FATHER_MOBILE_NO { get; set; }
            public string FATHER_CNIC { get; set; }
            public Nullable<double> ADMISSION_FEE { get; set; }
            public Nullable<double> MISC_FEE { get; set; }
            public Nullable<double> TUTION_FEE { get; set; }
            public Nullable<double> TOTAL_FEE { get; set; }
            public Nullable<double> ADMISSION_DISCOUNT { get; set; }
            public Nullable<double> MISC_DISCOUNT { get; set; }
            public Nullable<double> TUTION_DISCOUNT { get; set; }
            public Nullable<double> TOTAL_DISCOUNT { get; set; }
            public Nullable<double> PAYABLE_ADMISSION_FEE { get; set; }
            public Nullable<double> PAYABLE_MISC_FEE { get; set; }
            public Nullable<double> PAYABLE_TUTION_FEE { get; set; }
            public Nullable<double> TOTAL_PAYABLE_ADMISSION_FEE { get; set; }
            public Nullable<double> TOTAL_PAYABLE_TUTION_FEE { get; set; }
            public Nullable<double> TOTAL_PAYABLE_TUTION_MISC_FEE { get; set; }
            public string PROGRAM_NAME { get; set; }
            public string CampusName { get; set; }
            public Nullable<double> CMPCODE { get; set; }
            public Nullable<double> SEGCODE { get; set; }
            //-------------------------------------------------------------------
            public List<USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES_Result> userSubCategoryDetailsList { get; set; }
        }

        public class UserProfile 
        {
            public int? UserID { get; set; }
            public string AspNetUserID { get; set; }
            public Nullable<long> StudentID { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string FullName { get; set; }
            public PresentAddressObj presentAddressObj { get; set; }
            public PermanentAddressObj permanentAddressObj { get; set; }
            public Nullable<int> ProfileCompletionPercentage { get; set; }
            public string ContactNumber { get; set; }
            public string ContactNumber2 { get; set; }
            public Nullable<int> InstituteID { get; set; }
            public Nullable<int> UserTypeID { get; set; }
            public string UserTypeTitle { get; set; }
            public string UserAddedBy { get; set; }
            public string UserUpdatedBy { get; set; }
            public bool? UserStatus { get; set; }
            public string Email { get; set; }
            public string UserName { get; set; }
            public bool? isFromInstitute { get; set; } = true;
            public string Password { get; set; }
            public int? CmpCode { get; set; }
            public int? SegCode { get; set; }
            public string UserImageName { get; set; }
            public string ConnectionRemarks { get; set; }
            public int? ConnectionStatusID { get; set; }
            public string ConnectionEmail { get; set; }
            public string ConnectionContactNumber { get; set; }
            public List<UserSubcategoriesDetails> userSubCategoryDetailsList { get; set; }
        }

        //-----------------------------------USER_SUBCATEGORIES------------------------------------------------------//

        public class User_SubCategoryOrganizationDetails
        {
            public long? User_SubCategoryOrganizationID { get; set; }
            public string User_SubCategoryOrganizationName { get; set; }
            public string User_SubCategoryOrganizationNameInitials { get; set; }
            public Nullable<int> SubCategoryID { get; set; }
            public bool? User_SubCategoryOrganizationStatus { get; set; }
            public string SearchQuery { get; set; }
        }
        public class User_SubCategoryTitleDetails
        {
            public long? User_SubCategoryTitleID { get; set; }
            public string User_SubCategoryTitle { get; set; }
            public string User_SubCategoryTitleInitials { get; set; }
            public Nullable<int> SubCategoryID { get; set; }
            public bool? User_SubCategoryTitleStatus { get; set; }
            public string SearchQuery { get; set; }
        }

        public class UserMultiSubcategoriesDetails
        {
            public List<long?> User_SubCategoryIDList { get; set; }
            public int? AdminApprovalStatusID { get; set; }
            public string AdminApprovalStatusTitle { get; set; }
            public string User_SubCategoryUpdatedBy { get; set; }
            public bool? User_SubCategoryStatus { get; set; }
        }

        public class UserSubcategoriesDetails
        {
            public long? User_SubCategoryID { get; set; }
            public Nullable<int> UserID { get; set; }
            public Nullable<int> CategoryID { get; set; }
            public string CategoryTitle { get; set; }
            public Nullable<int> SubCategoryID { get; set; }
            public string SubCategoryTitle { get; set; }
            public string User_SubCategoryDescription { get; set; }
            public long? User_SubCategoryTitleID { get; set; }
            public string User_SubCategoryTitle { get; set; }
            public string User_SubCategoryTitleInitials { get; set; }
            public long? User_SubCategoryOrganizationID { get; set; }
            public string User_SubCategoryOrganizationName { get; set; }
            public string User_SubCategoryOrganizationNameInitials { get; set; }
            public Nullable<System.DateTime> StartDate { get; set; }
            public Nullable<System.DateTime> EndDate { get; set; }
            public Nullable<System.DateTime> PostedDateMinRange { get; set; }
            public Nullable<System.DateTime> PostedDateMaxRange { get; set; }
            public int? AdminApprovalStatusID { get; set; }
            public string AdminApprovalStatusTitle { get; set; }
            public string User_SubCategoryAddedBy { get; set; }
            public string User_SubCategoryUpdatedBy { get; set; }
            public bool? User_SubCategoryStatus { get; set; }
            public string SearchQuery { get; set; }
            public int? Pagenumber { get; set; }
            public int? Pagesize { get; set; }
            public string StudentFirstName { get; set; }
            public string StudentLastName { get; set; }
            public string Email { get; set; }
            public Nullable<double> STUDENT_ID { get; set; }
            public string CampusName { get; set; }
            public string ContactNumber { get; set; }
            public string ContactNumber2 { get; set; }
            public Nullable<long> StudentID { get; set; }
            public Nullable<int> UserTypeID { get; set; }
            public string UserTypeTitle { get; set; }
            public int? CmpCode { get; set; }
            public int? SegCode { get; set; }
            public string UserImageName { get; set; }
            public List<PostFiles> PostFilesList { get; set; }
            public List<POST_INTERACTIONS_GET_POST_INTERACTIONS_Result> postInteractionsList { get; set; }
        }

        public class PostFiles
        {
            public long? User_SubCategoryFileID { get; set; }
            public string User_SubCategoryFilename { get; set; }
            public bool? User_SubCategoryFileStatus { get; set; }
        }

        public class UserSubCategoryPostInteractions
        {
            public long? PostInteractionID { get; set; }
            public long? User_SubCategoryID { get; set; }
            public int? InteractionTypeID { get; set; }
            public string InteractionDescription { get; set; }
            public string Comments { get; set; }
            public int? InteractingUserID { get; set; }
            public string StayOnPost { get; set; }
            public string InteractionAddedBy { get; set; }
            public string InteractionUpdatedBy { get; set; }
            public bool? InteractionStatus { get; set; }
            public bool returnValue { get; set; }
            public string InteractingUserFullName { get; set; }
            public Nullable<long> InteractingStudentID { get; set; }
            public Nullable<double> InteractingStudentOracleID { get; set; }
        }

        
        public class UserProfileHelperForAlumniOrAdmin
        {
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public PresentAddressObj presentAddressObj { get; set; }
            public PermanentAddressObj permanentAddressObj { get; set; }
            public string ContactNumber { get; set; }
            public string ContactNumber2 { get; set; }
            public Nullable<int> InstituteID { get; set; }
            public Nullable<int> UserTypeID { get; set; }
            public string UserTypeTitle { get; set; }
            public string UserAddedBy { get; set; }
            public string Email { get; set; }
            public bool? isFromInstitute { get; set; } = true;
            public string Password { get; set; }
            public int? CmpCode { get; set; }
            public int? SegCode { get; set; }
            public DateTime? SyncDate { get; set; }
            public List<USERS_GET_ALUMNI_STUDENTS_Result> AlumniStudentsList { get; set; } = null;
        }

    }
}


















//public class AlumniStudentsHelper
//{
//    public long? StudentID { get; set; }
//    public string FirstName { get; set; }
//    public string LastName { get; set; }
//    public string Surname { get; set; }
//    public Nullable<System.DateTime> DOB { get; set; }
//    public Nullable<int> GenderID { get; set; }
//    public string DisplayPicture { get; set; }
//    public Nullable<System.DateTime> AddedDateTime { get; set; }
//    public bool Status { get; set; }
//    public Nullable<double> PROGRAM_ID { get; set; }
//    public Nullable<double> TRNNO { get; set; }
//    public string TRNDATE { get; set; }
//    public double? STUDENT_ID { get; set; }   //Tawajau
//    public string FORM_NO { get; set; }
//    public Nullable<double> AYID { get; set; }
//    public string AY_DESC { get; set; }
//    public Nullable<double> CAMPAIGN_ID { get; set; }
//    public string CAMPAIGN_NAME { get; set; }
//    public string CAMPAIGN_SHORT_NAME { get; set; }
//    public Nullable<double> CMPCODE { get; set; }
//    public string CMPNAME { get; set; }
//    public string CMP_SHORT_NAME { get; set; }
//    public Nullable<double> SEGCODE { get; set; }
//    public string SEGNAME { get; set; }
//    public string SEG_SHORT_NAME { get; set; }
//    public string ACCOUNT_NO { get; set; }
//    public Nullable<double> FYID { get; set; }
//    public Nullable<double> INQ_TYPE { get; set; }
//    public string INQ_TYPE_DESC { get; set; }
//    public string INQUIRY_TYPE { get; set; }
//    public string INQUIRY_TYPE_DESC { get; set; }
//    public Nullable<double> ADMISSION_TYPE { get; set; }
//    public string ADMISSION_TYPE_DESC { get; set; }
//    public Nullable<double> PRINCIPAL_VERIFY { get; set; }
//    public string PRINCIPAL_VERIFY_DATE { get; set; }
//    public string SHIFT_ID { get; set; }
//    public string SHIFT_DESC { get; set; }
//    public Nullable<double> PART { get; set; }
//    public Nullable<double> PRE_FLAG { get; set; }
//    public string PRE_FLAG_DATE { get; set; }
//    public string PRE_FLAG_UCODE { get; set; }
//    public string HEIGHT { get; set; }
//    public string WAIST { get; set; }
//    public string FIRST_NAME { get; set; }
//    public string LAST_NAME { get; set; }
//    public string FULL_NAME { get; set; }
//    public string DOB1 { get; set; }
//    public string GENDER { get; set; }
//    public string GENDER_DESC { get; set; }
//    public string FORMB_CNIC { get; set; }
//    public string EMAIL_ADDRESS { get; set; }
//    public string PIC_PATH { get; set; }
//    public string MOBILE_NO { get; set; }
//    public string LANDLINE_NO { get; set; }
//    public string FATHER_NAME { get; set; }
//    public string FATHER_MOBILE_NO { get; set; }
//    public string FATHER_CNIC { get; set; }
//    public string MOTHER_NAME { get; set; }
//    public string MOTHER_MOBILE_NO { get; set; }
//    public string MOTHER_CNIC { get; set; }
//    public string GUARDIAN_NAME { get; set; }
//    public string GUARDIAN_CNIC { get; set; }
//    public string GUARDIAN_MOBILE_NO { get; set; }
//    public string SMS_MOBILE_NO_TYPE { get; set; }
//    public string SMS_MOBILE_NO_TYPE_DESC { get; set; }
//    public string SMS_MOBILE_NO { get; set; }
//    public string SMS_MOBILE_NO_CNIC { get; set; }
//    public string KINSHIP_STUDENT_ID { get; set; }
//    public string SIBLING_STUDENT_ID { get; set; }
//    public Nullable<double> SECTION_ID { get; set; }
//    public string SECTION_NAME { get; set; }
//    public string SECTION_SHORT_NAME { get; set; }
//    public Nullable<double> ROLL_NO { get; set; }
//    public Nullable<double> FEE_ID { get; set; }
//    public Nullable<double> ADMISSION_FEE { get; set; }
//    public Nullable<double> MISC_FEE { get; set; }
//    public Nullable<double> TUTION_FEE { get; set; }
//    public Nullable<double> TOTAL_FEE { get; set; }
//    public Nullable<double> ADMISSION_DISCOUNT { get; set; }
//    public Nullable<double> MISC_DISCOUNT { get; set; }
//    public Nullable<double> TUTION_DISCOUNT { get; set; }
//    public Nullable<double> TOTAL_DISCOUNT { get; set; }
//    public Nullable<double> PAYABLE_ADMISSION_FEE { get; set; }
//    public Nullable<double> PAYABLE_MISC_FEE { get; set; }
//    public Nullable<double> PAYABLE_TUTION_FEE { get; set; }
//    public Nullable<double> TOTAL_PAYABLE_ADMISSION_FEE { get; set; }
//    public Nullable<double> TOTAL_PAYABLE_TUTION_FEE { get; set; }
//    public Nullable<double> TOTAL_PAYABLE_TUTION_MISC_FEE { get; set; }
//    public Nullable<bool> STRUCKOFF_FLAG { get; set; }
//    public string STRUCKOFF_BY { get; set; }
//    public string STRUCKOFF_DATE { get; set; }
//    public Nullable<bool> PROMOTE_FLAG { get; set; }
//    public Nullable<double> PROMOTE_BY { get; set; }
//    public string PROMOTE_DATE { get; set; }
//    public Nullable<bool> PASSOUT_FLAG { get; set; }
//    public string PASSOUT_BY { get; set; }
//    public string PASSOUT_DATE { get; set; }
//    public Nullable<bool> LEFT_FLAG { get; set; }
//    public string LEFT_BY { get; set; }
//    public string LEFT_DATE { get; set; }
//    public Nullable<bool> DROPOFF_FLAG { get; set; }
//    public string DROPOFF_DATE { get; set; }
//    public string DROPOFF_BY { get; set; }
//    public string TRANSPORT_STOP_ID { get; set; }
//    public Nullable<double> TRANSPORT_STOP_AMOUNT { get; set; }
//    public string TRANSPORT_STOP_DATE { get; set; }
//    public string TRANSPORT_DISCOUNT { get; set; }
//    public string TRANSPORT_EXTRA_AMT { get; set; }
//    public Nullable<double> PAYABLE_TRANSPORT_AMOUNT { get; set; }
//    public Nullable<double> COUNTRY_ID { get; set; }
//    public string COUNTRY_DESC { get; set; }
//    public Nullable<double> PROVINCE_ID { get; set; }
//    public string PROVINCE_DESC { get; set; }
//    public string CITY_DESC { get; set; }
//    public string LOCATION_DESC { get; set; }
//    public Nullable<double> LEVEL_ID { get; set; }
//    public string LEVEL_NAME { get; set; }
//    public string LEVEL_SHORT_NAME { get; set; }
//    public Nullable<double> CATEGORY_ID { get; set; }
//    public string CATEGORY_NAME { get; set; }
//    public string CATEGORY_SHORT_NAME { get; set; }
//    public Nullable<double> GRP_ID { get; set; }
//    public string GRP_NAME { get; set; }
//    public string GRP_SHORT_NAME { get; set; }
//    public Nullable<double> PROGRAM_ID_1 { get; set; }
//    public string PROGRAM_NAME { get; set; }
//    public string PROGRAM_SHORT_NAME { get; set; }
//    public Nullable<double> PROGRAM_TENURE { get; set; }
//    public Nullable<double> PROGRAM_LINE_ID { get; set; }
//    public string PROGRAM_LINE_NAME { get; set; }
//    public string PROGRAM_LINE_SHORT_NAME { get; set; }
//    public string REFERENCE_ID { get; set; }
//    public string REFERENCE_SOURCE { get; set; }
//    public string CMP_REFERENCE { get; set; }
//    public string CMP_REFERENCE_DETAIL { get; set; }
//    public Nullable<double> PRODUCT_SALE_FLAG { get; set; }
//    public string PRODUCT_ID { get; set; }
//    public string PRODUCT_PRICE { get; set; }
//    public Nullable<double> MATURE_FLAG { get; set; }
//    public string MATURE_DATE { get; set; }
//    public string REMARKS { get; set; }
//    public string XQUALIFICATION { get; set; }
//    public string XINSTITUTE_NAME { get; set; }
//    public string XDEGREE_YEAR { get; set; }
//    public string XROLLNO { get; set; }
//    public string XTOTAL_MARKS { get; set; }
//    public string XOBTAINED_MARKS { get; set; }
//    public string XGRADE_ID { get; set; }
//    public string XGRADE_DESC { get; set; }
//    public Nullable<double> ACADEMIC_PERIOD { get; set; }
//    public Nullable<System.DateTime> INSTALLMENT_FLAG_DATETIME { get; set; }
//    public Nullable<double> INSTALLMENT_FLAG { get; set; }
//    public Nullable<System.DateTime> FIRST_INS_PAID_FLAG_DATETIME { get; set; }
//    public Nullable<double> FIRST_INS_PAID_FLAG { get; set; }
//    public Nullable<double> INSTALLMENT_REVISE_FLAG { get; set; }
//    public Nullable<double> UCODE { get; set; }
//    public string ENT_DATE { get; set; }
//    public string LAST_UPDATE_BY { get; set; }
//    public string LAST_UPDATE_DATE { get; set; }
//    public Nullable<double> ACTIVE_FLAG { get; set; }
//    public Nullable<double> PROGRAM_ID_2 { get; set; }
//    public string PROGRAM_NAME_1 { get; set; }
//    public string PROGRAM_SHORT_NAME_1 { get; set; }
//    public Nullable<double> PROGRAM_TENURE_1 { get; set; }
//    public Nullable<double> GRP_ID_1 { get; set; }
//    public Nullable<double> UCODE_1 { get; set; }
//    public string ENT_DATE_1 { get; set; }
//    public string LAST_UPDATE_BY_1 { get; set; }
//    public string LAST_UPDATE_DATE_1 { get; set; }
//    public Nullable<double> ACTIVE_FLAG_1 { get; set; }
//    public Nullable<double> PROGRAM_ID_3 { get; set; }
//    public Nullable<double> PROGRAM_LINE_ID_1 { get; set; }
//    public string PROGRAM_LINE_NAME_1 { get; set; }
//    public string PROGRAM_LINE_SHORT_NAME_1 { get; set; }
//    public Nullable<double> GENDER_ID { get; set; }
//    public Nullable<double> SHIFT_ID_1 { get; set; }
//    public Nullable<double> UCODE_2 { get; set; }
//    public string ENT_DATE_2 { get; set; }
//    public string LAST_UPDATE_BY_2 { get; set; }
//    public string LAST_UPDATE_DATE_2 { get; set; }
//    public Nullable<double> ACTIVE_FLAG_2 { get; set; }
//    public string ReferralInstitute { get; set; }
//    public string ReferralPersonName { get; set; }
//    public Nullable<decimal> ReferralCommission { get; set; }
//    public Nullable<int> MatricRollNumber { get; set; }
//    public Nullable<int> PresentAddressCityID { get; set; }
//    public Nullable<int> PresentAddressAreaID { get; set; }
//    public string PRESENT_ADDRESS { get; set; }
//    public Nullable<int> PermanentAddressCityID { get; set; }
//    public Nullable<int> PermanentAddressAreaID { get; set; }
//    public string PERMANENT_ADDRESS { get; set; }
//    public string BoardRegisterationNumber { get; set; }
//    public Nullable<long> SectionBatchID { get; set; }
//    public string Class_Title { get; set; }
//    public string SectionBatchTitle { get; set; }
//    public string RollNumber { get; set; }
//}
