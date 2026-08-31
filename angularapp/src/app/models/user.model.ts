export interface User
{
    UserId?:number;
    Email?: string;
    UserName?: string;
    MobileNumber?:string;
    UserRole?: 'Admin' | 'Customer';  // Enum values only
}