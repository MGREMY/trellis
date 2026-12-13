// Authentication
export * from './lib/authentication/auth-guards';
export {
  AUTH_SERVICE,
  type AuthClient,
  type IAuthService,
} from './lib/authentication/auth-service';
export * from './lib/authentication/create-auth';

// Authorization
export {
  AUTHORIZATION_SERVICE,
  type IAuthorizationService,
} from './lib/authorization/authorization-service';
export * from './lib/authorization/authorized-guard';
export * from './lib/authorization/create-authorization';
export * from './lib/authorization/handlers';
export * from './lib/authorization/requirement';

// BFF
export * from './lib/bff/bff-client';
export * from './lib/bff/bff-interceptor';
