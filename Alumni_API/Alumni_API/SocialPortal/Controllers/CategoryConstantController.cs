using SocialPortal.BLL;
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
    [RoutePrefix("api/CategoryConstant")]
    public class CategoryConstantController : ApiController
    {
        // POST api/Users/GetCategoryConstants
        [HttpPost]
        [Route("GetCategoryConstants")]
        public List<CATEGORY_CONSTANT_GET_CATEGORY_CONSTANTS_Result> GetCategoryConstants()
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    return entities.CATEGORY_CONSTANT_GET_CATEGORY_CONSTANTS().ToList<CATEGORY_CONSTANT_GET_CATEGORY_CONSTANTS_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }

        }

        // Post api/Users/GetSubCategoryConstants
        [HttpPost]
        [Route("GetSubCategoryConstants")]
        public List<CATEGORY_CONSTANT_GET_SUB_CATEGORY_CONSTANTS_Result> GetSubCategoryConstants(ConstantHelper.CategoryConstantsDetail categoryConstantsDetail)
        {
            try
            {
                using (Entities entities = new Entities())
                {
                    return entities.CATEGORY_CONSTANT_GET_SUB_CATEGORY_CONSTANTS(categoryConstantsDetail.categoryID, categoryConstantsDetail.subCategoryID).ToList<CATEGORY_CONSTANT_GET_SUB_CATEGORY_CONSTANTS_Result>();
                }
            }
            catch (Exception ex)
            {
                var e = ex;
                return null;
            }

        }
    }
}
