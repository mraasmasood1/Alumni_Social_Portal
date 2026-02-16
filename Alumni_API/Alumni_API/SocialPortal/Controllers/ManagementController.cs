using SocialPortal.BLL;
using SocialPortal.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Data;

namespace SocialPortal.Controllers
{
    [Authorize]
    [AllowAnonymous]
    [RoutePrefix("api/Management")]
    public class ManagementController : ApiController
    {
        // POST api/Management/AddEditManagement
        [HttpPost]
        [Route("AddEditManagement")]
        public ModuleManagement AddEditManagement(ModuleManagement module)
        {
            try
            {
                using (Entities e = new Entities())
                {
                    string TitleInitials = string.Join(string.Empty, module.Title.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s[0]));
                    List<int?> returnValues = new List<int?>();
                    if (module.ModuleID == 1)  //Country
                    {
                        if (module.IsEditMode != true)
                        {
                            returnValues = e.COUNTRIES_ADD_COUNTRY(module.Title).ToList<int?>();
                        }
                        else
                        {
                            e.COUNTRIES_UPDATE_COUNTRY_BY_COUNTRY_ID(module.ID, module.Title, module.Status);
                        }
                    }
                    else if (module.ModuleID == 2) //State
                    {
                        if (module.IsEditMode != true)
                        {
                            returnValues = e.STATES_ADD_STATE(module.ParentID, module.Title).ToList<int?>();
                        }
                        else
                        {
                            e.STATES_UPDATE_STATE_BY_STATE_ID(module.ID, module.Status, module.ParentID, module.Title);
                        }
                    }
                    else if (module.ModuleID == 3) //City
                    {
                        if (module.IsEditMode != true)
                        {
                            returnValues = e.CITY_ADD_CITY(module.ParentID, module.Title).ToList<int?>();
                        }
                        else
                        {
                            e.CITY_UPDATE_CITY_BY_CITY_AND_STATE_ID(module.ID, module.Status, module.ParentID, module.Title);
                        }
                    }
                    else if (module.ModuleID == 4) //Area
                    {
                        if (module.IsEditMode != true)
                        {
                            returnValues = e.AREA_ADD_AREA(module.ParentID, module.Title).ToList<int?>();
                        }
                        else
                        {
                            e.AREA_UPDATE_AREA_BY_AREA_ID(module.ID, module.Status, module.ParentID, module.Title);
                        }
                    }
                    else if (module.ModuleID == 5) //OraganizationOrInstitute
                    {
                        if (module.IsEditMode != true)
                        {
                            returnValues = e.SUBCATEGORIES_ADD_ORGANIZATION(module.Title, TitleInitials, module.ParentID).ToList<int?>();
                        }
                        else
                        {
                            e.SUBCATEGORIES_UPDATE_ORGANIZATION(module.ID, module.Title, TitleInitials, module.ParentID, module.Status);
                        }
                    }
                    else if (module.ModuleID == 6) //DegreeOrJobOrSkillTitle
                    {
                        if (module.IsEditMode != true)
                        {
                            returnValues = e.SUBCATEGORIES_ADD_TITLE(module.Title, TitleInitials, module.ParentID).ToList<int?>();
                        }
                        else
                        {
                            e.SUBCATEGORIES_UPDATE_TITLE(module.ID, module.Title, TitleInitials, module.ParentID, module.Status);
                        }
                    }

                    if (returnValues != null && returnValues.Count > 0)
                    {
                        module.ID = returnValues[0];
                    }
                    return module;
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }
        }

        //*********************************************GET APIs*********************************************************************//

        // POST api/Management/GetCountriesByCountryID
        [HttpPost]
        [Route("GetCountriesByCountryID")]
        public List<COUNTRIES_GET_COUNTRIES_BY_COUNTRY_ID_Result> GetCountriesByCountryID(GetAreaAndCity areaAndcity)
        {
            try
            {
                using (Entities e = new Entities())
                {
                    return e.COUNTRIES_GET_COUNTRIES_BY_COUNTRY_ID(areaAndcity.CountryID, areaAndcity.Status).ToList<COUNTRIES_GET_COUNTRIES_BY_COUNTRY_ID_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }
        }

        // POST api/Management/GetStatesByStateAndCountryID
        [HttpPost]
        [Route("GetStatesByStateAndCountryID")]
        public List<STATES_GET_STATES_BY_STATE_AND_COUNTRY_ID_Result> GetStatesByStateAndCountryID(GetAreaAndCity areaAndcity)
        {
            try
            {
                using (Entities e = new Entities())
                {
                    return e.STATES_GET_STATES_BY_STATE_AND_COUNTRY_ID(areaAndcity.StateID, areaAndcity.CountryID, areaAndcity.Status).ToList<STATES_GET_STATES_BY_STATE_AND_COUNTRY_ID_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }
        }

        // POST api/Management/GetCitiesByCityIDAndStateID
        [HttpPost]
        [Route("GetCitiesByCityIDAndStateID")]
        public List<CITY_GET_CITIES_BY_CITY_AND_STATE_ID_Result> GetCitiesByCityIDAndStateID(GetAreaAndCity areaAndcity)
        {
            try
            {
                using (Entities e = new Entities())
                {
                    return e.CITY_GET_CITIES_BY_CITY_AND_STATE_ID(areaAndcity.CityID, areaAndcity.StateID, areaAndcity.Status).ToList<CITY_GET_CITIES_BY_CITY_AND_STATE_ID_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }
        }


        // POST api/Management/GetAreasByAreaAndCityID
        [HttpPost]
        [Route("GetAreasByAreaAndCityID")]
        public List<AREA_GET_AREAS_BY_AREA_AND_CITY_ID_Result> GetAreasByAreaAndCityID(GetAreaAndCity areaAndcity)
        {
            try
            {
                using (Entities e = new Entities())
                {
                    return e.AREA_GET_AREAS_BY_AREA_AND_CITY_ID(areaAndcity.AreaID, areaAndcity.CityID, areaAndcity.Status).ToList<AREA_GET_AREAS_BY_AREA_AND_CITY_ID_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }
        }


        #region AlumniSurvey

        // POST api/Management/AddEditAlumniSurvey
        [HttpPost]
        [Route("AddEditAlumniSurvey")]
        public bool AddEditAlumniSurvey(AlumniSurveyEntry survey)
        {
            try
            {
                using (Entities e = new Entities())
                {
                    if (survey.AlumniSurveyID != null)
                    {
                        //update
                        e.UPDATE_ALUMNI_SURVEY(survey.AlumniSurveyID, survey.AlumniEmail, survey.AlumniName, survey.FatherName, survey.AlumniContactNumber,survey.PostalAddress,
                             survey.CurrentUniversityName, survey.CurrentDegree, survey.CareerPlans, survey.IsEmployeed, survey.OrganizationName, survey.AvailableForEvent, survey.Status);
                    }
                    else
                    {
                        //add
                        e.ADD_ALUMNI_SURVEY(survey.AlumniEmail, survey.AlumniName, survey.FatherName, survey.AlumniContactNumber,survey.PostalAddress,
                             survey.CurrentUniversityName, survey.CurrentDegree, survey.CareerPlans, survey.IsEmployeed,survey.OrganizationName, survey.AvailableForEvent);
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return false;
            }
        }
        #endregion

    }
}
