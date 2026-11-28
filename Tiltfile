# Local development: `tilt up` deploys the dependencies into the kind cluster
# (deploy/kind/cluster.yaml); `tilt down` removes them again.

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
    resource_deps=['cnpg-operator'],
    labels=['database'],
)
