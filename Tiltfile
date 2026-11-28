# Local development: `tilt up` deploys the dependencies into the kind cluster
# (deploy/kind/kind-config.yaml); `tilt down` removes them again.

# Never deploy to anything but the local cluster.
allow_k8s_contexts('kind-storyapp')

# Tilt masks Secret values in its logs. The only Secret is the local dev login, which
# equals the namespace name, so masking would hide the namespace instead.
secret_settings(disable_scrub=True)

load('ext://helm_resource', 'helm_repo', 'helm_resource')
load('ext://namespace', 'namespace_create')

namespace_create('storyapp')

helm_repo('cnpg', 'https://cloudnative-pg.github.io/charts', labels=['database'])

# The CloudNativePG operator manages the Postgres cluster below.
helm_resource(
    'cnpg-operator',
    'cnpg/cloudnative-pg',
    namespace='cnpg-system',
    flags=['--version=0.29.2', '--create-namespace', '--wait'],
    resource_deps=['cnpg'],
    labels=['database'],
)

k8s_yaml('deploy/postgres/secret-local.yaml')

# Namespace and login Secret as one named resource, instead of Tilt's "uncategorized".
k8s_resource(
    new_name='storyapp-base',
    objects=['storyapp:namespace', 'postgres-app:secret:storyapp'],
    labels=['database'],
)

helm_resource(
    'postgres',
    'cnpg/cluster',
    namespace='storyapp',
    flags=[
        '--version=0.9.0',
        '--values=deploy/postgres/values.yaml',
        '--values=deploy/postgres/values-local.yaml',
    ],
    deps=['deploy/postgres/values.yaml', 'deploy/postgres/values-local.yaml'],
    resource_deps=['cnpg-operator', 'storyapp-base'],
    labels=['database'],
)

# Green only once Postgres is reachable on localhost:5432 (NodePort, see
# deploy/kind/kind-config.yaml); the Service routing lags a few seconds behind "Ready".
local_resource(
    'postgres-ready',
    cmd='for i in $(seq 1 150); do nc -z 127.0.0.1 5432 && exit 0; sleep 2; done; '
        + 'echo "Postgres not reachable on localhost:5432 after 5 minutes"; exit 1',
    resource_deps=['postgres'],
    labels=['database'],
)
