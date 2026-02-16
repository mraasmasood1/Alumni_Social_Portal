using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SocialPortal.BLL
{
    public class ModuleManagement
    {
        public bool? IsEditMode { get; set; }
        public int? ModuleID { get; set; }    //CustomModuleID 1:Country,2:State,3:City,4:Area,5:OraganizationOrInstitute,6:DegreeOrJobOrSkillTitle
        public int? ID { get; set; }
        public int? ParentID { get; set; }
        public string Title { get; set; }
        public bool? Status { get; set; }
        //public string TitleInitials { get; set; }
    }
    public class AlumniSurveyEntry
    {
        public long? AlumniSurveyID { get; set; }
        public string AlumniEmail { get; set; }
        public string AlumniName { get; set; }
        public string FatherName { get; set; }
        public string AlumniContactNumber { get; set; }
        public string PostalAddress { get; set; }
        public string CurrentUniversityName { get; set; }
        public string CurrentDegree { get; set; }
        public string CareerPlans { get; set; }
        public bool? IsEmployeed { get; set; }
        public string OrganizationName { get; set; }
        public bool? AvailableForEvent { get; set; }
        public bool? Status { get; set; }
    }

    public class GetAreaAndCity
    {
        public int? AreaID { get; set; }
        public int? CityID { get; set; }
        public int? StateID { get; set; }
        public int? CountryID { get; set; }
        public string Title { get; set; }
        public bool? Status { get; set; }
    }
}