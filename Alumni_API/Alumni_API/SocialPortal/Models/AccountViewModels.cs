using SocialPortal.BLL;
using System;
using System.Collections.Generic;

namespace SocialPortal.Models
{
    // Models returned by AccountController actions.

    public class ExternalLoginViewModel
    {
        public string Name { get; set; }

        public string Url { get; set; }

        public string State { get; set; }
    }

    public class ManageInfoViewModel
    {
        public string LocalLoginProvider { get; set; }

        public string Email { get; set; }

        public IEnumerable<UserLoginInfoViewModel> Logins { get; set; }

        public IEnumerable<ExternalLoginViewModel> ExternalLoginProviders { get; set; }
    }

    public class UserInfoViewModel
    {
        public string AspNetUserID { get; set; }
        public string Email { get; set; }
        public bool HasRegistered { get; set; }
        public string LoginProvider { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public Nullable<int> InstituteID { get; set; }
        public Nullable<int> UserTypeID { get; set; }
        public string UserTypeTitle { get; set; }
        public int UserID { get; set; }
        public string UserImageName { get; set; }
    }

    public class UserLoginInfoViewModel
    {
        public string LoginProvider { get; set; }

        public string ProviderKey { get; set; }
    }
}
