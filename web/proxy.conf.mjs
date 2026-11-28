// Dev-server proxy: forwards /api to the API, so the app calls it on its own origin (apiUrl "").
// API_PROXY_TARGET points it elsewhere, e.g. in CI; the default is the Host's http profile.
const target = process.env.API_PROXY_TARGET ?? 'http://localhost:5080';

export default {
  '/api': {
    target,
    changeOrigin: true,
  },
};
