using SocialPortal.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;

namespace SocialPortal.Controllers
{
    [Authorize]
    [AllowAnonymous]
    [RoutePrefix("api/Constants")] 
    public class ConstantsController : ApiController
    {
        [HttpGet]
        [Route("GetAllCompanies")]
        public List<GET_ALL_CAMPUS_MASTERS_KN_Result> GetAllCompanies()
        {
            using (Entities _entities = new Entities())
            {
                return _entities.GET_ALL_CAMPUS_MASTERS_KN().ToList<GET_ALL_CAMPUS_MASTERS_KN_Result>();
            }
        }

        [HttpGet]
        [Route("GetCampusesByCmpCode")]
        public List<GET_CAMPUS_DETAIL_BY_CMP_CODE_KN_Result> GetCampusesByCmpCode(int? cmpcode)
        {
            using (Entities _entities = new Entities())
            {
                return _entities.GET_CAMPUS_DETAIL_BY_CMP_CODE_KN(cmpcode).ToList<GET_CAMPUS_DETAIL_BY_CMP_CODE_KN_Result>();
            }
        }

        [HttpGet]
        [Route("GetAllOraclePrograms")]
        public List<GET_ORACLE_PROGRAMS_KN_Result> GetAllOraclePrograms()
        {
            using (Entities _entities = new Entities())
            {
                return _entities.GET_ORACLE_PROGRAMS_KN().ToList<GET_ORACLE_PROGRAMS_KN_Result>();
            }
        }

        [HttpGet]
        [Route("GetAllHouses")]
        public List<GET_ALL_HOUSES_Result> GetAllHouses()
        {
            using (Entities _entities = new Entities())
            {
                return _entities.GET_ALL_HOUSES().ToList<GET_ALL_HOUSES_Result>();
            }
        }


        [HttpGet]
        [Route("GetOracleCampaigns")]
        public List<GET_ALL_ORACLE_CAMPAIGNS_KN_Result> GetOracleCampaigns()
        {
            using (Entities _entities = new Entities())
            {
                return _entities.GET_ALL_ORACLE_CAMPAIGNS_KN().ToList<GET_ALL_ORACLE_CAMPAIGNS_KN_Result>();
            }
        }

        [HttpGet]
        [Route("GetConnectionStatuses")]
        public List<CONNECTION_STATUS_GET_CONNECTION_STATUES_Result> GetConnectionStatuses()
        {
            using (Entities _entities = new Entities())
            {
                return _entities.CONNECTION_STATUS_GET_CONNECTION_STATUES().ToList<CONNECTION_STATUS_GET_CONNECTION_STATUES_Result>();
            }
        }

        [HttpGet]
        [Route("MarkConnectionStatus")]
        public bool MarkConnectionStatus(long? UserID,int? ConnectionStatusID)
        {
            using (Entities _entities = new Entities())
            {
                 _entities.MARK_CONNECTION_STATUS(ConnectionStatusID, UserID);
                return true;
            }
        }
    }
}
