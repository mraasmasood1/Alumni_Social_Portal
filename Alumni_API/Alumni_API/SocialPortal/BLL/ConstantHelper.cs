using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;

namespace SocialPortal.BLL
{
    public class ConstantHelper
    {
        public class CategoryConstantsDetail
        {
            public int? categoryID { get; set; }
            public int? subCategoryID { get; set; }
        }

        public static string UPLOAD_USER_IMAGE_BASE_URL = HttpContext.Current.Server.MapPath("~/Uploads/Users/Images/");
        public static string UPLOAD_POST_FILE_BASE_URL = HttpContext.Current.Server.MapPath("~/Uploads/Posts/Files/");

        public const int UserTypeID = 1;
        public const int AdminID = 1;                           
        public const int AlumniID = 2;

        public const int PostID = 2;
        public const int Job_VacancyID = 3;
        public const int Upcoming_DeadlineID = 4;
        public const int Knowledge_RelatedID = 5;
        public const int Upcoming_EventID = 6;
        public const int AnnouncementID = 7;
        public const int BirthdayID = 8;
        public const int AchievementID = 9;

        public const int AcademicsID = 3;
        public const int SchoolID = 10;
        public const int CollegeID = 11;
        public const int UniversityID = 12;

        public const int JobsID = 7;
        public const int JobID = 13;

        public const int SkillsID = 6;	
        public const int Skill_ExpertiseID = 14;	

        public const int Post_InteractionID = 4;
        public const int LikedID = 15;
        public const int DislikedID = 16;
        public const int InterestedID = 17;
        public const int Not_InterestedID = 18;
        public const int CongratulatedID = 19;
        public const int BidID = 20;
        public const int CommentedID = 24;

        public const int AdminApprovalStatusID = 5;
        public const int ApprovedID = 21;
        public const int RejectedID = 22;
        public const int PendingID = 23;

        //public static double NotNullCaseAddition(object checkValue,double Value,double AddToValue,object comparisonValue)
        //{
        //    return checkValue == comparisonValue ? Value + 0 : Value + AddToValue;
        //}

        public static void EXCEPTION_LOG(string FileName, object PrintData)
        {
            try
            {
                string filename = UPLOAD_POST_FILE_BASE_URL + FileName + ".txt";
                string combinedPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, filename);
                using (System.IO.StreamWriter file = new System.IO.StreamWriter(combinedPath, true))
                {
                    file.WriteLine("                    **********************************");
                    file.WriteLine("                    " + DateTime.Now.ToString());
                    file.WriteLine("                ____________________________________");
                    file.WriteLine(PrintData.ToString());
                    file.WriteLine("_____________________________________________________________________________________________________________________________________________________");
                }
            }
            catch (Exception ex)
            {

            }
        }
    }
}