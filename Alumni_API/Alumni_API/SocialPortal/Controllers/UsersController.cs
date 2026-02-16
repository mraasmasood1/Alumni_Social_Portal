using Microsoft.AspNet.Identity;
using SocialPortal.BLL;
using SocialPortal.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;
using System.Data;

namespace SocialPortal.Controllers
{
    [Authorize]
    //[AllowAnonymous]
    [RoutePrefix("api/Users")]
    public class UsersController : ApiController
    {
        private static int Count = 0;

        #region Users
        // POST api/Users/GetUsers ********************************************************************************************************
        [AllowAnonymous]
        [HttpPost]
        [Route("GetUsers")]
        public List<AccountUserHelper.GetUsersDetails> GetUsers(AccountUserHelper.GetUsers getUser)
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    List<AccountUserHelper.GetUsersDetails> getUsersDetailsList = new List<AccountUserHelper.GetUsersDetails>();

                    var UsersList = entities.USERS_GET_USERS(getUser.UserID, getUser.AspNetUserID, getUser.UserTypeID, getUser.SearchQuery, getUser.CountryID, getUser.StateID, getUser.AreaID, getUser.CityID, getUser.Pagenumber, getUser.Pagesize, getUser.Status).ToList<USERS_GET_USERS_Result>();

                    if (UsersList != null && UsersList.Count > 0)
                    {
                        foreach (var user in UsersList)
                        {
                            AccountUserHelper.GetUsersDetails usersDetailsObj = new AccountUserHelper.GetUsersDetails();
                            usersDetailsObj.UserID = user.UserID;
                            usersDetailsObj.AspNetUserID = user.AspNetUserID;
                            usersDetailsObj.StudentID = user.StudentID;
                            usersDetailsObj.FirstName = user.FirstName;
                            usersDetailsObj.LastName = user.LastName;
                            usersDetailsObj.FullName = user.FullName;
                            usersDetailsObj.ProfileCompletionPercentage = user.ProfileCompletionPercentage;
                            usersDetailsObj.ContactNumber = user.ContactNumber;
                            usersDetailsObj.ContactNumber2 = user.ContactNumber2;
                            usersDetailsObj.InstituteID = user.InstituteID;
                            usersDetailsObj.UserTypeID = user.UserTypeID;
                            usersDetailsObj.UserTypeTitle = user.UserTypeTitle;
                            usersDetailsObj.UserAddedBy = user.UserAddedBy;
                            usersDetailsObj.UserUpdatedBy = user.UserUpdatedBy;
                            usersDetailsObj.UserStatus = user.UserStatus;
                            usersDetailsObj.Email = user.Email;
                            usersDetailsObj.UserName = user.UserName;
                            usersDetailsObj.UserImageName = user.UserImageName;
                            usersDetailsObj.ConnectionStatus = user.ConnectionStatus;
                            usersDetailsObj.ConnectionRemarks = user.ConnectionRemarks;
                            usersDetailsObj.ConnectionStatusID = user.ConnectionStatusID;
                            usersDetailsObj.ConnectionEmail = user.ConnectionEmail;
                            usersDetailsObj.ConnectionContactNumber = user.ConnectionContactNumber;

                            //-----------------------------------STUDENT_TABLE_DATA-----------------------------------------------------
                            usersDetailsObj.STUDENT_ID = user.STUDENT_ID;
                            usersDetailsObj.GENDER = user.GENDER;
                            usersDetailsObj.FORMB_CNIC = user.FORMB_CNIC;
                            usersDetailsObj.EMAIL_ADDRESS = user.EMAIL_ADDRESS;
                            usersDetailsObj.FATHER_NAME = user.FATHER_NAME;
                            usersDetailsObj.FATHER_MOBILE_NO = user.FATHER_MOBILE_NO;
                            usersDetailsObj.FATHER_CNIC = user.FATHER_CNIC;
                            usersDetailsObj.ADMISSION_FEE = user.ADMISSION_FEE;
                            usersDetailsObj.MISC_FEE = user.MISC_FEE;
                            usersDetailsObj.TUTION_FEE = user.TUTION_FEE;
                            usersDetailsObj.TOTAL_FEE = user.TOTAL_FEE;
                            usersDetailsObj.ADMISSION_DISCOUNT = user.ADMISSION_DISCOUNT;
                            usersDetailsObj.MISC_DISCOUNT = user.MISC_DISCOUNT;
                            usersDetailsObj.TUTION_DISCOUNT = user.TUTION_DISCOUNT;
                            usersDetailsObj.TOTAL_DISCOUNT = user.TOTAL_DISCOUNT;
                            usersDetailsObj.PAYABLE_ADMISSION_FEE = user.PAYABLE_ADMISSION_FEE;
                            usersDetailsObj.PAYABLE_MISC_FEE = user.PAYABLE_MISC_FEE;
                            usersDetailsObj.PAYABLE_TUTION_FEE = user.PAYABLE_TUTION_FEE;
                            usersDetailsObj.TOTAL_PAYABLE_ADMISSION_FEE = user.TOTAL_PAYABLE_ADMISSION_FEE;
                            usersDetailsObj.TOTAL_PAYABLE_TUTION_FEE = user.TOTAL_PAYABLE_TUTION_FEE;
                            usersDetailsObj.TOTAL_PAYABLE_TUTION_MISC_FEE = user.TOTAL_PAYABLE_TUTION_MISC_FEE;
                            usersDetailsObj.PROGRAM_NAME = user.PROGRAM_NAME;
                            usersDetailsObj.CampusName = user.CampusName;
                            usersDetailsObj.CMPCODE = user.CMPCODE;
                            usersDetailsObj.SEGCODE = user.SEGCODE;

                            //-----------------------------------PRESENT_ADDRESS-----------------------------------------------------
                            usersDetailsObj.presentAddressObj = new AccountUserHelper.PresentAddressObj();
                            usersDetailsObj.presentAddressObj.PresentAddressCountryID = user.PresentAddressCountryID;
                            usersDetailsObj.presentAddressObj.PresentAddressCountryTitle = user.PresentAddressCountryTitle;
                            usersDetailsObj.presentAddressObj.PresentAddressStateID = user.PresentAddressStateID;
                            usersDetailsObj.presentAddressObj.PresentAddressStateTitle = user.PresentAddressStateTitle;
                            usersDetailsObj.presentAddressObj.PresentAddressCityID = user.PresentAddressCityID;
                            usersDetailsObj.presentAddressObj.PresentAddressCityTitle = user.PresentAddressCityTitle;
                            usersDetailsObj.presentAddressObj.PresentAddressAreaID = user.PresentAddressAreaID;
                            usersDetailsObj.presentAddressObj.PresentAddressAreaTitle = user.PresentAddressAreaTitle;
                            usersDetailsObj.presentAddressObj.PresentStreetAddress = user.PresentStreetAddress;

                            //---------------------------------PERMANENT_ADDRESS--------------------------------------------------------
                            usersDetailsObj.permanentAddressObj = new AccountUserHelper.PermanentAddressObj();
                            usersDetailsObj.permanentAddressObj.PermanentAddressCountryID = user.PermanentAddressCountryID;
                            usersDetailsObj.permanentAddressObj.PermanentAddressCountryTitle = user.PermanentAddressCountryTitle;
                            usersDetailsObj.permanentAddressObj.PermanentAddressStateID = user.PermanentAddressStateID;
                            usersDetailsObj.permanentAddressObj.PermanentAddressStateTitle = user.PermanentAddressStateTitle;
                            usersDetailsObj.permanentAddressObj.PermanentAddressCityID = user.PermanentAddressCityID;
                            usersDetailsObj.permanentAddressObj.PermanentAddressCityTitle = user.PermanentAddressCityTitle;
                            usersDetailsObj.permanentAddressObj.PermanentAddressAreaID = user.PermanentAddressAreaID;
                            usersDetailsObj.permanentAddressObj.PermanentAddressAreaTitle = user.PermanentAddressAreaTitle;
                            usersDetailsObj.permanentAddressObj.PermanentStreetAddress = user.PermanentStreetAddress;

                            List<USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES_Result> categoryQueryResult = entities.USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES(null, user.UserID, null, null, null, null, null, null, null, true, null, null, null, null, null).ToList<USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES_Result>();
                            if (categoryQueryResult != null && categoryQueryResult.Count > 0)
                            {
                                int universityOrJobInfoAvailable = categoryQueryResult.Where(a => a.SubCategoryID == ConstantHelper.UniversityID || a.SubCategoryID == ConstantHelper.JobID).Count();
                                int skillsInfoAvailable = categoryQueryResult.Where(a => a.SubCategoryID == ConstantHelper.Skill_ExpertiseID).Count();

                                usersDetailsObj.ProfileCompletionPercentage += skillsInfoAvailable > 0 ? 10 : 0;
                                usersDetailsObj.ProfileCompletionPercentage += universityOrJobInfoAvailable > 0 ? 10 : 0;

                                usersDetailsObj.userSubCategoryDetailsList = getUser.IsJobSkillsOrAcademicsInfoRequired == true ? categoryQueryResult : null;
                            }
                            usersDetailsObj.ProfileCompletionPercentage = usersDetailsObj.ProfileCompletionPercentage >= 100 ? 100 : usersDetailsObj.ProfileCompletionPercentage;

                            if (user.ProfileCompletionPercentage >= (getUser.MinProfileCompletionPercentage ?? 0) && user.ProfileCompletionPercentage <= (getUser.MaxProfileCompletionPercentage ?? 100))
                            {
                                getUsersDetailsList.Add(usersDetailsObj);
                            }
                        }
                    }
                    return getUsersDetailsList.OrderByDescending(a => a.ProfileCompletionPercentage).ToList();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }

        }

        // POST api/Users/GetCampusStrength **************************************************************************************************
        [HttpPost]
        [Route("GetCampusStrength")]
        public List<AccountUserHelper.campusStrengthReturnObj> GetCampusStrength(AccountUserHelper.CampusStrengthDetails details)
        {
            try
            {
                using (Entities _entities = new Entities())
                {
                    List<AccountUserHelper.campusStrengthReturnObj> campusStrengthReturnObjs = new List<AccountUserHelper.campusStrengthReturnObj>();
                    var res = _entities.GET_CAMPUS_STRENGTH(details.CmpCode, details.SegCode, details.OracleCampaignID, details.OracleProgramID, details.Part, details.ShiftID, details.GenderID, details.SearchQuery, details.CategoryID, details.StudentID,details.ConnectionStatusID, details.Pagenumber, details.Pagesize).ToList<GET_CAMPUS_STRENGTH_Result>();
                    foreach (var r in res)
                    {
                        var userData = _entities.USERS_GET_USERS(r.UserID, null, null, null, null, null, null, null, null, null, null).ToList<USERS_GET_USERS_Result>();
                        var QueryList = _entities.USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES(null, r.UserID, null, null, null, null, null, null, null, true, null, null, null, null, null).ToList<USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES_Result>();

                        AccountUserHelper.campusStrengthReturnObj obj = new AccountUserHelper.campusStrengthReturnObj();
                        obj.StudentID = r.StudentID;
                        //obj.FORMB_CNIC = r.FORMB_CNIC;
                        //obj.FATHER_CNIC = r.FATHER_CNIC;
                        obj.CampusTitle = r.CampusTitle;
                        obj.HouseTitle = r.HouseTitle;
                        obj.StudentName = r.StudentName;
                        obj.OracleStudentID = r.OracleStudentID;
                        obj.ProgramTitle = r.ProgramTitle;
                        obj.BatchTitle = r.BatchTitle;
                        obj.PASSOUT_FLAG = r.PASSOUT_FLAG;
                        obj.PROMOTE_FLAG = r.PROMOTE_FLAG;
                        obj.STRUCKOFF_FLAG = r.STRUCKOFF_FLAG;
                        obj.LEFT_FLAG = r.LEFT_FLAG;
                        //obj.RollNumber = r.RollNumber;
                        obj.AdmissionTitle = r.AdmissionTitle;
                        obj.ADMISSION_TYPE = r.ADMISSION_TYPE;
                       // obj.FIRST_INS_PAID_FLAG = r.FIRST_INS_PAID_FLAG;
                        //obj.INSTALLMENT_FLAG = r.INSTALLMENT_FLAG;
                        obj.CATEGORY_ID = r.CATEGORY_ID;
                        //obj.TotalPackageAmount = r.TotalPackageAmount;
                        //obj.InstallmentsCount = r.InstallmentsCount;
                        //obj.RowNumber = r.RowNumber;
                        //obj.NumericRollNumber = r.NumericRollNumber;
                        //obj.SectionTitle = r.SectionTitle;
                        //obj.SectionBatchID = r.SectionBatchID;
                        obj.FatherName = r.FatherName;
                        obj.ContactNumber = r.ContactNumber;
                        obj.Part = r.Part;
                        obj.ProgramConstantID = r.ProgramConstantID;
                        //obj.Admission_Fee = r.Admission_Fee;
                        //obj.Tution_Fee = r.Tution_Fee;
                        //obj.Misc_Fee = r.Misc_Fee;
                        //obj.Admission_Discount = r.Admission_Discount;
                        //obj.Tution_Discount = r.Tution_Discount;
                        //obj.Misc_Discount = r.Misc_Discount;
                        //obj.XOBTAINED_MARKS = r.XOBTAINED_MARKS;
                        //obj.XTOTAL_MARKS = r.XTOTAL_MARKS;
                        obj.CAMPAIGN_ID = r.CAMPAIGN_ID;
                        obj.CmpCode = r.CmpCode;
                        obj.SegCode = r.SegCode;
                        obj.CampusID = r.CampusID;
                        obj.UserID = r.UserID;
                        obj.UserTypeID = r.UserTypeID;
                        obj.UserTypeTitle = r.UserTypeTitle;
                        obj.ConnectionStatus = r.ConnectionStatus;
                        obj.ConnectionStatusID = r.ConnectionStatusID;
                        obj.ConnectionRemarks = r.ConnectionRemarks;
                        obj.ConnectionEmail = r.ConnectionEmail;
                        obj.ConnectionContactNumber = r.ConnectionContactNumber;
                        obj.ProfileCompletionPercentage = userData.Count > 0 ? userData[0].ProfileCompletionPercentage : 0;
                        if (QueryList != null && QueryList.Count > 0)
                        {
                            int jobsCount = 0, skillsCount = 0;
                            List<string> SchoolNamesList = new List<string>();
                            List<string> CollegeNamesList = new List<string>();
                            List<string> UniversityNamesList = new List<string>();
                            foreach (var q in QueryList)
                            {
                                if (q.SubCategoryID == ConstantHelper.SchoolID)
                                {
                                    obj.SchoolAddedCount++;
                                    SchoolNamesList.Add(q.User_SubCategoryOrganizationName + "(" + q.User_SubCategoryTitle + ")");
                                }
                                else if (q.SubCategoryID == ConstantHelper.CollegeID)
                                {
                                    obj.CollegeAddedCount++;
                                    CollegeNamesList.Add(q.User_SubCategoryOrganizationName + "(" + q.User_SubCategoryTitle + ")");
                                }
                                else if (q.SubCategoryID == ConstantHelper.UniversityID)
                                {
                                    obj.UniversityAddedCount++;
                                    UniversityNamesList.Add(q.User_SubCategoryOrganizationName + "(" + q.User_SubCategoryTitle + ")");
                                }

                                jobsCount += q.SubCategoryID == ConstantHelper.JobID ? 1 : 0;
                                skillsCount += q.SubCategoryID == ConstantHelper.Skill_ExpertiseID ? 1 : 0;
                            }
                            obj.ProfileCompletionPercentage += skillsCount > 0 ? 10 : 0;
                            obj.ProfileCompletionPercentage += (jobsCount > 0 || obj.UniversityAddedCount > 0) ? 10 : 0;

                            obj.SchoolName = string.Join(",", SchoolNamesList);
                            obj.CollegeName = string.Join(",", CollegeNamesList);
                            obj.UniversityName = string.Join(",", UniversityNamesList);
                        }
                        campusStrengthReturnObjs.Add(obj);
                    }

                    return campusStrengthReturnObjs;
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }
        }

        // POST api/Users/AddSubCategoriesForMultipleUsers    //University,School,jobs etc *******************************************************
        [HttpPost]
        [Route("AddSubCategoriesForMultipleUsers")]
        public string AddSubCategoriesForMultipleUsers(AccountUserHelper.MultiUserSubcategory details)
        {
            try
            {
                if (details.UserIDsList != null && details.UserIDsList.Count > 0)
                {
                    foreach (var userID in details.UserIDsList)
                    {
                        using (Entities _entities = new Entities())
                        {
                            _entities.USER_SUBCATEGORIES_ADD_USER_SUB_CATEGORY(userID, details.CategoryID, details.CategoryTitle, details.SubCategoryID, details.SubCategoryTitle, details.User_SubCategoryDescription, details.User_SubCategoryTitleID, details.User_SubCategoryTitle, details.User_SubCategoryTitleInitials, details.User_SubCategoryOrganizationID, details.User_SubCategoryOrganizationName, details.User_SubCategoryOrganizationNameInitials, details.StartDate, details.EndDate, null, null, details.User_SubCategoryAddedBy);
                        }

                    }
                    return "ADDED SUCCESSFULLY";
                }
                else
                {
                    return "NO DATA TO ADD";
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return "false";
            }
        }

        // POST api/Users/UpdateSubCategoriesForMultipleUsers  *******************************************************
        [HttpPost]
        [Route("UpdateSubCategoriesForMultipleUsers")]   //FOR APPROVALS AND DELETE
        public string UpdateSubCategoriesForMultipleUsers(AccountUserHelper.UserMultiSubcategoriesDetails details)
        {
            try
            {
                if (details.User_SubCategoryIDList != null && details.User_SubCategoryIDList.Count > 0)
                {
                    foreach (var userSubcategoryID in details.User_SubCategoryIDList)
                    {
                        using (Entities entities = new Entities())
                        {
                            entities.USER_SUBCATEGORIES_UPDATE_USER_SUB_CATEGORY(userSubcategoryID, null, null, null, null, null, null, null, null, null, null, null, null, null, null, details.AdminApprovalStatusID, details.AdminApprovalStatusTitle, details.User_SubCategoryUpdatedBy, details.User_SubCategoryStatus);

                        }
                    }
                    return "UPDATED SUCCESSFULLY";
                }
                else
                {
                    return "NO DATA TO UPDATE";
                }

            }
            catch (Exception ex)
            {
                var e = ex;
                return "NOT UPDATED";
            }

        }


        // POST api/Users/UpdateUserByUserIdAndAspUserId  *******************************************************
        [AllowAnonymous]
        [HttpPost]
        [Route("UpdateUserByUserIdAndAspUserId")]
        public string UpdateUserByUserIdAndAspUserId(AccountUserHelper.UserProfile model)
        {
            try
            {
                using (Entities _entities = new Entities())
                {
                    string passwordh = null;
                    if (model.Password != null)
                    {
                        PasswordHasher passwordHasher = new PasswordHasher();
                        passwordh = passwordHasher.HashPassword(model.Password);
                    }
                    model.presentAddressObj = model.presentAddressObj ?? new AccountUserHelper.PresentAddressObj() ;
                    model.permanentAddressObj = model.permanentAddressObj ?? new AccountUserHelper.PermanentAddressObj() ;
                    var res = _entities.USERS_UPDATE_USER_BY_USER_ID_AND_ASP_USER_ID(model.UserID, model.AspNetUserID, model.StudentID, model.FirstName, model.LastName, model.FullName, model.presentAddressObj.PresentAddressCountryID, model.presentAddressObj.PresentAddressCountryTitle, model.presentAddressObj.PresentAddressStateID, model.presentAddressObj.PresentAddressStateTitle, model.presentAddressObj.PresentAddressCityID, model.presentAddressObj.PresentAddressCityTitle, model.presentAddressObj.PresentAddressAreaID, model.presentAddressObj.PresentAddressAreaTitle, model.presentAddressObj.PresentStreetAddress, model.permanentAddressObj.PermanentAddressCountryID, model.permanentAddressObj.PermanentAddressCountryTitle, model.permanentAddressObj.PermanentAddressStateID, model.permanentAddressObj.PermanentAddressStateTitle, model.permanentAddressObj.PermanentAddressCityID, model.permanentAddressObj.PermanentAddressCityTitle, model.permanentAddressObj.PermanentAddressAreaID, model.permanentAddressObj.PermanentAddressAreaTitle, model.permanentAddressObj.PermanentStreetAddress, model.ProfileCompletionPercentage, model.ContactNumber, model.ContactNumber2, model.InstituteID, model.UserTypeID, model.UserTypeTitle, model.UserUpdatedBy, model.UserStatus, model.Email, passwordh, model.UserImageName,model.ConnectionRemarks,model.ConnectionStatusID,model.ConnectionEmail,model.ConnectionContactNumber).ToList<string>();
                    if (res != null && res.Count > 0)
                    {
                        if (model.UserID != null)
                        {
                            _entities.USER_SUBCATEGORIES_DELETE_USER_SUB_CATEGORY(null, model.UserID, ConstantHelper.AcademicsID, null, model.UserUpdatedBy, false);
                            _entities.USER_SUBCATEGORIES_DELETE_USER_SUB_CATEGORY(null, model.UserID, ConstantHelper.JobsID, null, model.UserUpdatedBy, false);
                            _entities.USER_SUBCATEGORIES_DELETE_USER_SUB_CATEGORY(null, model.UserID, ConstantHelper.SkillsID, null, model.UserUpdatedBy, false);
                            if (model.userSubCategoryDetailsList != null && model.userSubCategoryDetailsList.Count > 0)
                            {
                                foreach (var details in model.userSubCategoryDetailsList)
                                {
                                    using (Entities _entities2 = new Entities())
                                    {
                                        if (details.User_SubCategoryID != null)
                                        {
                                            _entities2.USER_SUBCATEGORIES_UPDATE_USER_SUB_CATEGORY(details.User_SubCategoryID, details.UserID, details.CategoryID, details.CategoryTitle, details.SubCategoryID, details.SubCategoryTitle, details.User_SubCategoryDescription, details.User_SubCategoryTitleID, details.User_SubCategoryTitle, details.User_SubCategoryTitleInitials, details.User_SubCategoryOrganizationID, details.User_SubCategoryOrganizationName, details.User_SubCategoryOrganizationNameInitials, details.StartDate, details.EndDate, details.AdminApprovalStatusID, details.AdminApprovalStatusTitle, model.UserUpdatedBy, true);
                                        }
                                        else
                                        {
                                            _entities2.USER_SUBCATEGORIES_ADD_USER_SUB_CATEGORY(details.UserID, details.CategoryID, details.CategoryTitle, details.SubCategoryID, details.SubCategoryTitle, details.User_SubCategoryDescription, details.User_SubCategoryTitleID, details.User_SubCategoryTitle, details.User_SubCategoryTitleInitials, details.User_SubCategoryOrganizationID, details.User_SubCategoryOrganizationName, details.User_SubCategoryOrganizationNameInitials, details.StartDate, details.EndDate, details.AdminApprovalStatusID, details.AdminApprovalStatusTitle, model.UserUpdatedBy);
                                        }
                                    }
                                }
                            }
                        }
                        return res[0];
                    }
                    else
                    {
                        return "Not Updated";
                    }
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                //return ex.ToString();
                return "SOMETHING WENT WRONG";
            }
        }

        #endregion

        #region UserSubcategories

        // POST api/Users/AddUserSubCategory  *************************************************************************
        [AllowAnonymous]
        [HttpPost]
        [Route("AddUserSubCategory")]
        public string AddUserSubCategory(AccountUserHelper.UserSubcategoriesDetails addUserSubcategory)
        {
            try
            {
                using (Entities e = new Entities())
                {
                    var rq = e.USER_SUBCATEGORIES_ADD_USER_SUB_CATEGORY(addUserSubcategory.UserID, addUserSubcategory.CategoryID, addUserSubcategory.CategoryTitle, addUserSubcategory.SubCategoryID, addUserSubcategory.SubCategoryTitle, addUserSubcategory.User_SubCategoryDescription, addUserSubcategory.User_SubCategoryTitleID, addUserSubcategory.User_SubCategoryTitle, addUserSubcategory.User_SubCategoryTitleInitials, addUserSubcategory.User_SubCategoryOrganizationID, addUserSubcategory.User_SubCategoryOrganizationName, addUserSubcategory.User_SubCategoryOrganizationNameInitials, addUserSubcategory.StartDate, addUserSubcategory.EndDate, addUserSubcategory.AdminApprovalStatusID, addUserSubcategory.AdminApprovalStatusTitle, addUserSubcategory.User_SubCategoryAddedBy).ToList<long?>();
                    if (rq.Count > 0)
                    {
                        AccountUserHelper.AttachmentsHelper.AddOrEditUserSubCategoryFiles(addUserSubcategory.PostFilesList, rq[0]);
                    }
                    return "ADDED SUCCESSFULLY";
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return "NOT ADDED";
            }

        }

        // POST api/Users/UpdateUserSubCategory *************************************************************************
        [HttpPost]
        [Route("UpdateUserSubCategory")]
        public string UpdateUserSubCategory(AccountUserHelper.UserSubcategoriesDetails addUserSubcategory)
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    entities.USER_SUBCATEGORIES_UPDATE_USER_SUB_CATEGORY(addUserSubcategory.User_SubCategoryID, addUserSubcategory.UserID, addUserSubcategory.CategoryID, addUserSubcategory.CategoryTitle, addUserSubcategory.SubCategoryID, addUserSubcategory.SubCategoryTitle, addUserSubcategory.User_SubCategoryDescription, addUserSubcategory.User_SubCategoryTitleID, addUserSubcategory.User_SubCategoryTitle, addUserSubcategory.User_SubCategoryTitleInitials, addUserSubcategory.User_SubCategoryOrganizationID, addUserSubcategory.User_SubCategoryOrganizationName, addUserSubcategory.User_SubCategoryOrganizationNameInitials, addUserSubcategory.StartDate, addUserSubcategory.EndDate, addUserSubcategory.AdminApprovalStatusID, addUserSubcategory.AdminApprovalStatusTitle, addUserSubcategory.User_SubCategoryUpdatedBy, addUserSubcategory.User_SubCategoryStatus);
                    AccountUserHelper.AttachmentsHelper.AddOrEditUserSubCategoryFiles(addUserSubcategory.PostFilesList, addUserSubcategory.User_SubCategoryID);
                    return "UPDATED SUCCESSFULLY";
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return "NOT UPDATED";
            }

        }

        // POST api/Users/GetUserSubcategories *************************************************************************
        [AllowAnonymous]
        [HttpPost]
        [Route("GetUserSubcategories")]
        public List<AccountUserHelper.UserSubcategoriesDetails> GetUserSubcategories(AccountUserHelper.UserSubcategoriesDetails getUserSubcategory)
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    List<AccountUserHelper.UserSubcategoriesDetails> userSubcategoriesDetails = new List<AccountUserHelper.UserSubcategoriesDetails>();
                    var res = entities.USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES(getUserSubcategory.User_SubCategoryID, getUserSubcategory.UserID, getUserSubcategory.CategoryID, getUserSubcategory.SubCategoryID, getUserSubcategory.User_SubCategoryTitleID, getUserSubcategory.User_SubCategoryOrganizationID, getUserSubcategory.StartDate, getUserSubcategory.EndDate, getUserSubcategory.AdminApprovalStatusID, getUserSubcategory.User_SubCategoryStatus, getUserSubcategory.SearchQuery, getUserSubcategory.Pagenumber, getUserSubcategory.Pagesize, getUserSubcategory.PostedDateMinRange, getUserSubcategory.PostedDateMaxRange).ToList<USER_SUBCATEGORIES_GET_USERS_SUB_CATEGORIES_Result>();
                    if (res != null && res.Count > 0)
                    {
                        foreach (var r in res)
                        {
                            AccountUserHelper.UserSubcategoriesDetails details = new AccountUserHelper.UserSubcategoriesDetails();
                            if (r.StudentID == null)
                            {
                                details.User_SubCategoryID = r.User_SubCategoryID;
                                details.UserID = r.UserID;
                                details.CategoryID = r.CategoryID;
                                details.CategoryTitle = r.CategoryTitle;
                                details.SubCategoryID = r.SubCategoryID;
                                details.SubCategoryTitle = r.SubCategoryTitle;
                                details.User_SubCategoryDescription = r.User_SubCategoryDescription;
                                details.User_SubCategoryTitleID = r.User_SubCategoryTitleID;
                                details.User_SubCategoryTitle = r.User_SubCategoryTitle;
                                details.User_SubCategoryTitleInitials = r.User_SubCategoryTitleInitials;
                                details.User_SubCategoryOrganizationID = r.User_SubCategoryOrganizationID;
                                details.User_SubCategoryOrganizationName = r.User_SubCategoryOrganizationName;
                                details.User_SubCategoryOrganizationNameInitials = r.User_SubCategoryOrganizationNameInitials;
                                details.StartDate = r.StartDate;
                                details.EndDate = r.EndDate;
                                details.AdminApprovalStatusID = r.AdminApprovalStatusID;
                                details.AdminApprovalStatusTitle = r.AdminApprovalStatusTitle;
                                details.User_SubCategoryAddedBy = r.User_SubCategoryAddedBy;
                                details.User_SubCategoryUpdatedBy = r.User_SubCategoryUpdatedBy;
                                details.User_SubCategoryStatus = r.User_SubCategoryStatus;
                                details.StudentFirstName = r.FirstName;
                                details.StudentLastName = r.LastName;
                                details.Email = r.Email;
                                details.ContactNumber = r.ContactNumber;
                                details.ContactNumber2 = r.ContactNumber2;
                                details.StudentID = r.StudentID;
                                details.UserTypeID = r.UserTypeID;
                                details.UserTypeTitle = r.UserTypeTitle;
                                details.UserImageName = r.UserImageName;
                            }
                            else
                            {
                                var rQ = entities.GET_CAMPUS_STRENGTH(getUserSubcategory.CmpCode, getUserSubcategory.SegCode, null, null, null, null, null, null, null, r.StudentID,null,null,null).ToList<GET_CAMPUS_STRENGTH_Result>();
                                if (rQ.Count > 0)
                                {
                                    details.STUDENT_ID = rQ[0].OracleStudentID;
                                    details.CampusName = rQ[0].CampusTitle;
                                    details.User_SubCategoryID = r.User_SubCategoryID;
                                    details.UserID = r.UserID;
                                    details.CategoryID = r.CategoryID;
                                    details.CategoryTitle = r.CategoryTitle;
                                    details.SubCategoryID = r.SubCategoryID;
                                    details.SubCategoryTitle = r.SubCategoryTitle;
                                    details.User_SubCategoryDescription = r.User_SubCategoryDescription;
                                    details.User_SubCategoryTitleID = r.User_SubCategoryTitleID;
                                    details.User_SubCategoryTitle = r.User_SubCategoryTitle;
                                    details.User_SubCategoryTitleInitials = r.User_SubCategoryTitleInitials;
                                    details.User_SubCategoryOrganizationID = r.User_SubCategoryOrganizationID;
                                    details.User_SubCategoryOrganizationName = r.User_SubCategoryOrganizationName;
                                    details.User_SubCategoryOrganizationNameInitials = r.User_SubCategoryOrganizationNameInitials;
                                    details.StartDate = r.StartDate;
                                    details.EndDate = r.EndDate;
                                    details.AdminApprovalStatusID = r.AdminApprovalStatusID;
                                    details.AdminApprovalStatusTitle = r.AdminApprovalStatusTitle;
                                    details.User_SubCategoryAddedBy = r.User_SubCategoryAddedBy;
                                    details.User_SubCategoryUpdatedBy = r.User_SubCategoryUpdatedBy;
                                    details.User_SubCategoryStatus = r.User_SubCategoryStatus;
                                    details.StudentFirstName = r.FirstName;
                                    details.StudentLastName = r.LastName;
                                    details.Email = r.Email;
                                    details.ContactNumber = r.ContactNumber;
                                    details.ContactNumber2 = r.ContactNumber2;
                                    details.StudentID = r.StudentID;
                                    details.UserTypeID = r.UserTypeID;
                                    details.UserTypeTitle = r.UserTypeTitle;
                                    details.UserImageName = r.UserImageName;
                                    details.CmpCode = rQ[0].CmpCode;
                                    details.SegCode = rQ[0].SegCode;
                                }
                                else { details = null; }
                            }
                            if (r.CategoryID == ConstantHelper.PostID && details != null)
                            {
                                details.PostFilesList = new List<AccountUserHelper.PostFiles>();
                                var fileLs = entities.GET_USER_SUBCATEGORY_FILES(null, r.User_SubCategoryID, true).ToList<GET_USER_SUBCATEGORY_FILES_Result>();
                                if (fileLs.Count > 0)
                                {
                                    foreach (var f in fileLs)
                                    {
                                        AccountUserHelper.PostFiles filesObj = new AccountUserHelper.PostFiles();
                                        filesObj.User_SubCategoryFileID = f.User_SubCategoryFileID;
                                        filesObj.User_SubCategoryFilename = f.User_SubCategoryFilename;
                                        filesObj.User_SubCategoryFileStatus = f.User_SubCategoryFileStatus;
                                        details.PostFilesList.Add(filesObj);
                                    }
                                }
                                details.postInteractionsList = entities.POST_INTERACTIONS_GET_POST_INTERACTIONS(r.User_SubCategoryID, null, null, null, true, null, null, null).ToList<POST_INTERACTIONS_GET_POST_INTERACTIONS_Result>();
                            }
                            if (details != null)
                            {
                                userSubcategoriesDetails.Add(details);
                            }
                            
                        }
                    }
                    return userSubcategoriesDetails;
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }

        }

        #endregion

        #region Post_Interactions

        // POST api/Users/AddEditPostInteraction *************************************************************************
        [HttpPost]
        [Route("AddEditPostInteraction")]
        public AccountUserHelper.UserSubCategoryPostInteractions AddEditPostInteraction(AccountUserHelper.UserSubCategoryPostInteractions interaction)
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    if (interaction.PostInteractionID != null)
                    {
                        entities.POST_INTERACTIONS_UPDATE_POST_INTERACTION(interaction.PostInteractionID, interaction.User_SubCategoryID, interaction.InteractionTypeID, interaction.InteractionDescription, interaction.Comments, interaction.InteractingUserID, interaction.StayOnPost, interaction.InteractionUpdatedBy, interaction.InteractionStatus);
                    }
                    else
                    {
                        var existingPost = entities.POST_INTERACTIONS_GET_POST_INTERACTIONS(interaction.User_SubCategoryID, null, interaction.InteractionTypeID, interaction.InteractingUserID, false, null, null, null).ToList<POST_INTERACTIONS_GET_POST_INTERACTIONS_Result>();
                        if (existingPost.Count > 0)
                        {
                            entities.POST_INTERACTIONS_UPDATE_POST_INTERACTION(existingPost[0].PostInteractionID, interaction.User_SubCategoryID, interaction.InteractionTypeID, interaction.InteractionDescription, interaction.Comments, interaction.InteractingUserID, interaction.StayOnPost, interaction.InteractionUpdatedBy, true);
                            interaction.PostInteractionID = existingPost[0].PostInteractionID;
                        }
                        else
                        {
                            var queryResult = entities.POST_INTERACTIONS_ADD_POST_INTERACTION(interaction.User_SubCategoryID, interaction.InteractionTypeID, interaction.InteractionDescription, interaction.Comments, interaction.InteractingUserID, interaction.StayOnPost, interaction.InteractionAddedBy).ToList<long?>();
                            interaction.PostInteractionID = queryResult.Count > 0 ? queryResult[0] : null;
                        }
                    }
                    var res = entities.Users.First(a => a.UserID == interaction.InteractingUserID);
                    interaction.InteractingUserFullName = res.FirstName + " " + res.LastName;
                    interaction.InteractingStudentID = res.StudentID;
                    interaction.returnValue = true;
                    return interaction;
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }

        }
        #endregion

        #region SubCategoriesOrganization

        //POST api/Users/GetOrganizationsOrInstitutes
        [AllowAnonymous]
        [HttpPost]
        [Route("GetOrganizationsOrInstitutes")]
        public List<SUBCATEGORIES_GET_USER_SUBCATEORY_ORGANIZATIONS_Result> GetOrganizationsOrInstitutes(AccountUserHelper.User_SubCategoryOrganizationDetails org)
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    return entities.SUBCATEGORIES_GET_USER_SUBCATEORY_ORGANIZATIONS(org.User_SubCategoryOrganizationID, org.SubCategoryID, org.User_SubCategoryOrganizationStatus, org.SearchQuery).ToList<SUBCATEGORIES_GET_USER_SUBCATEORY_ORGANIZATIONS_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }

        }

        #endregion

        #region SubCategoriesTitles

        //POST api/Users/GetSubcategoryTitle
        [AllowAnonymous]
        [HttpPost]
        [Route("GetSubcategoryTitle")]
        public List<SUBCATEGORIES_GET_USER_SUBCATEORY_TITLES_Result> GetSubcategoryTitle(AccountUserHelper.User_SubCategoryTitleDetails org)
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    return entities.SUBCATEGORIES_GET_USER_SUBCATEORY_TITLES(org.User_SubCategoryTitleID, org.SubCategoryID, org.User_SubCategoryTitleStatus, org.SearchQuery).ToList<SUBCATEGORIES_GET_USER_SUBCATEORY_TITLES_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }

        }

        #endregion

       

        #region UploadPicture/File
        private class NamedMultipartFormDataStreamProvider : MultipartFormDataStreamProvider
        {
            public NamedMultipartFormDataStreamProvider(string fileName) : base(fileName)
            {
            }

            public override string GetLocalFileName(System.Net.Http.Headers.HttpContentHeaders headers)
            {
                string fileName = base.GetLocalFileName(headers);
                if (!string.IsNullOrEmpty(headers.ContentDisposition.FileName))
                {
                    fileName = headers.ContentDisposition.FileName;
                }
                if (fileName.StartsWith("\"") && fileName.EndsWith("\""))
                {
                    fileName = fileName.Trim('"');
                }
                if (fileName.Contains(@"/") || fileName.Contains(@"\"))
                {
                    fileName = Path.GetFileName(fileName);
                }
                var ext = fileName.Split('.');
                int len = ext.Length;

                fileName = System.DateTime.Now.ToString("yyyyMMddHHmmssms") + Count + "." + ext[len - 1];

                Count++;
                return fileName;
            }
        }

        [HttpPost]
        [AllowAnonymous]
        [Route("UploadUserPicture")]
        public async Task<object> UploadUserPicture()
        {
            Count = 0;
            if (!Request.Content.IsMimeMultipartContent("form-data"))
            {
                throw new HttpResponseException
                 (Request.CreateResponse(HttpStatusCode.UnsupportedMediaType));
            }
            NamedMultipartFormDataStreamProvider streamProvider = new NamedMultipartFormDataStreamProvider(ConstantHelper.UPLOAD_USER_IMAGE_BASE_URL);
            await Request.Content.ReadAsMultipartAsync(streamProvider);

            return new
            {
                FileNames = streamProvider.FileData.Select(entry => Path.GetFileName(entry.LocalFileName)),
            };
        }
        #endregion


    }
}