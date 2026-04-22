pipeline {
    agent any

    environment {
        APP_NAME = 'emme-app'
        DOCKER_PORT = '5000'
        LOG_VOLUME = 'emme-app-logs'
        UPLOAD_VOLUME = 'emme-app-uploads'

        GIT_CREDENTIALS = 'github-developer-access-emme-jenkins'
        GIT_BRANCH = 'developer'
        GIT_URL = 'https://github.com/inovistech/emme.git'
    }

    stages {
        stage('Clean Workspace') {
            steps {
                cleanWs()
            }
        }

        stage('Checkout') {
            steps {
                checkout([
                    $class: 'GitSCM',
                    branches: [[name: "*/${GIT_BRANCH}"]],
                    userRemoteConfigs: [[
                        url: "${GIT_URL}",
                        credentialsId: "${GIT_CREDENTIALS}"
                    ]]
                ])
            }
        }

        stage('Docker Build & Deploy') {
            steps {
                script {
                    sh "docker stop ${APP_NAME} || true"
                    sh "docker rm ${APP_NAME} || true"
                    sh "docker rmi ${APP_NAME} || true"

                    sh "docker volume create ${LOG_VOLUME} || true"
                    sh "docker volume create ${UPLOAD_VOLUME} || true"

                    sh "docker build -t ${APP_NAME} ."

                    sh """
                    docker run -d \
                      --name ${APP_NAME} \
                      -p ${DOCKER_PORT}:8000 \
                      -v ${LOG_VOLUME}:/app/logs \
                      -v ${UPLOAD_VOLUME}:/app/wwwroot/uploads \
                      ${APP_NAME}
                    """
                }
            }
        }
    }
}
