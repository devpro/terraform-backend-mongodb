# Start the backend

The team needs one place for the state.
The backend is one container, and it keeps everything in a MongoDB database.

## Two containers

1. Write the Compose file.
   MongoDB runs as a replica set of one member, because the backend then saves a state and its history in one transaction.
   The health check declares this replica set the first time:

   ```bash exec target=docker console=alice
   mkdir -p ~/lab/backend && cd ~/lab/backend
   tee compose.yaml <<EOT
   name: tfbackend

   services:
     mongodb:
       image: mongo:${MONGODB_VERSION}
       container_name: mongodb
       command: ["--replSet", "rs0", "--bind_ip_all"]
       volumes:
         - mongodb-data:/data/db
       healthcheck:
         test: >
           mongosh --quiet --eval '
             try { rs.status() } catch (error) {
               rs.initiate({ _id: "rs0", members: [{ _id: 0, host: "mongodb:27017" }] })
             }
             quit(db.hello().isWritablePrimary ? 0 : 1)'
         interval: 3s
         timeout: 10s
         retries: 20

     backend:
       image: ${BACKEND_IMAGE}
       container_name: backend
       depends_on:
         mongodb:
           condition: service_healthy
       environment:
         DatabaseSettings__ConnectionString: mongodb://mongodb:27017/?replicaSet=rs0
         DatabaseSettings__DatabaseName: tfbackend
         Features__IsHttpsRedirectionEnabled: "false"
       ports:
         - 127.0.0.1:9001:8080

   volumes:
     mongodb-data:
   EOT
   ```

2. Start both containers:

   <!-- verify: requires=network timeout=180 -->

   ```bash exec target=docker console=alice
   docker compose up --detach
   ```

3. Wait until the backend answers.
   The answer must be `Healthy`:

   <!-- verify: timeout=90 expect="Healthy" -->

   ```bash exec target=docker console=alice
   timeout 60 bash -c 'until curl -sf http://127.0.0.1:9001/health; do sleep 1; done'; echo
   ```

> [!WARNING]
> This lab uses plain HTTP and a database without a password, on one machine that nobody else can reach.
> In production, HTTPS protects the backend, because Terraform sends the password with each request, and MongoDB asks for a login.

## The indexes and the users

1. Tell `tfbeadm` where MongoDB is.
   The script runs `mongosh` in a container of the same network:

   ```bash exec target=docker console=alice
   export MONGODB_URI=mongodb://mongodb:27017/tfbackend
   export MONGODB_CONTAINERNAME=mongodb MONGODB_CONTAINERNETWORK=tfbackend_default
   ```

2. Create the indexes.
   Two of them are unique, and they make sure that a project has one state and one lock:

   <!-- verify: timeout=120 expect="All indexes created successfully" -->

   ```bash exec target=docker console=alice
   tfbeadm create-indexes
   ```

3. Make a random password for each person, in files that only this user can read.
   Alice and Bob work in the team `web`, and Carol works in the team `data`:

   ```bash exec target=docker console=alice
   mkdir -p ~/lab/secrets && chmod 700 ~/lab/secrets && cd ~/lab/secrets
   for user in alice bob carol; do head -c 24 /dev/urandom | base64 > ${user}.txt; done
   ls -l
   ```

4. Create the three users.
   The last word of each command is the **tenant**, the name of the team, and a user can only reach the states of this tenant:

   <!-- verify: timeout=60 expect="User created successfully" -->

   ```bash exec target=docker console=alice
   tfbeadm create-user alice web < alice.txt
   tfbeadm create-user bob web < bob.txt
   tfbeadm create-user carol data < carol.txt
   ```

The backend is ready.
Its database is empty, and the shop is still in the file of Alice.
