import { HttpContextToken } from '@angular/common/http';

/** Marks the request loading the user: its 401 means "anonymous", not "session expired". */
export const IS_USER_REQUEST = new HttpContextToken<boolean>(() => false);
