import { useEffect, useState, useRef } from 'react';

type DriverProfile = {
  driverId: string;
  name: string;
  vehicle: string;
  available: boolean;
  latitude: number;
  longitude: number;
};

type TripRecord = {
  tripId: string;
  riderId: string;
  driverId: string;
  status: string;
  startLatitude: number;
  startLongitude: number;
  endLatitude: number;
  endLongitude: number;
  fare: number;
};

// Phase 3: Real-time message types
type RealtimeMessage = {
  messageType: string;
  entityId: string | null;
  timestamp: string;
  payload: any;
};

type NotificationPayload = {
  recipientId: string;
  recipientType: string;
  title: string;
  message: string;
  actionUrl: string | null;
  createdAt: string;
};

type DriverLocationMessage = {
  driverId: string;
  latitude: number;
  longitude: number;
  updatedAt: string;
};

type RideRequestDto = {
  riderId: string;
  pickupLatitude: number;
  pickupLongitude: number;
  destinationLatitude: number;
  destinationLongitude: number;
};

const env = import.meta.env;
const api = {
  rider: env.VITE_RIDER_API || 'http://localhost:5101',
  driver: env.VITE_DRIVER_API || 'http://localhost:5102',
  trip: env.VITE_TRIP_API || 'http://localhost:5103',
  location: env.VITE_LOCATION_API || 'http://localhost:5104',
  notification: env.VITE_NOTIFICATION_API || 'http://localhost:5106',
  analytics: env.VITE_ANALYTICS_API || 'http://localhost:5107'
};

// Convert HTTP to WS
const getWebSocketUrl = (httpUrl: string, userId: string) => {
  const wsUrl = httpUrl.replace('http://', 'ws://').replace('https://', 'wss://');
  return `${wsUrl}/ws/${userId}`;
};

const fetchJson = async <T,>(url: string, options?: RequestInit): Promise<T> => {
  const response = await fetch(url, options);
  if (!response.ok) {
    const text = await response.text();
    throw new Error(`Request failed: ${response.status} ${text}`);
  }
  return response.json() as Promise<T>;
};


function App() {
  const [activeTab, setActiveTab] = useState<'rider' | 'driver' | 'trips'>('rider');
  const [driverId, setDriverId] = useState('');
  const [riderId, setRiderId] = useState('rider-1');
  const [driverName, setDriverName] = useState('Jane Driver');
  const [vehicle, setVehicle] = useState('Hybrid Sedan');
  const [pickupLatitude, setPickupLatitude] = useState(37.7749);
  const [pickupLongitude, setPickupLongitude] = useState(-122.4194);
  const [destinationLatitude, setDestinationLatitude] = useState(37.7849);
  const [destinationLongitude, setDestinationLongitude] = useState(-122.4094);
  const [tripList, setTripList] = useState<TripRecord[]>([]);
  const [availableDrivers, setAvailableDrivers] = useState<DriverProfile[]>([]);
  const [notifications, setNotifications] = useState<NotificationPayload[]>([]);
  const [message, setMessage] = useState('');
  
  // Phase 3: Real-time WebSocket state
  const [driverLocations, setDriverLocations] = useState<Map<string, DriverLocationMessage>>(new Map());
  const [currentRealtimeConnection, setCurrentRealtimeConnection] = useState<'none' | 'rider' | 'driver'>('none');
  const wsRef = useRef<WebSocket | null>(null);

  useEffect(() => {
    loadTripList();
    fetchAvailableDrivers();
    fetchNotifications();
  }, []);

  // Phase 3: WebSocket connection management
  const connectRealtimeChannel = (userId: string, userType: 'rider' | 'driver') => {
    disconnectRealtimeChannel();
    
    try {
      const wsUrl = getWebSocketUrl(api.notification, userId);
      const ws = new WebSocket(wsUrl);
      
      ws.onopen = () => {
        console.log(`Connected to real-time channel for ${userType}: ${userId}`);
        setCurrentRealtimeConnection(userType);
        setMessage(`Connected to live updates as ${userType}`);
      };
      
      ws.onmessage = (event) => {
        try {
          const realtimeMsg: RealtimeMessage = JSON.parse(event.data);
          
          if (realtimeMsg.messageType === 'notification') {
            const notif = realtimeMsg.payload as NotificationPayload;
            setNotifications(prev => [notif, ...prev]);
            setMessage(`New notification: ${notif.title}`);
          } else if (realtimeMsg.messageType === 'driver-location') {
            const location = realtimeMsg.payload as DriverLocationMessage;
            setDriverLocations(prev => {
              const updated = new Map(prev);
              updated.set(location.driverId, location);
              return updated;
            });
          }
        } catch (error) {
          console.error('Failed to parse real-time message:', error);
        }
      };
      
      ws.onerror = (error) => {
        console.error('WebSocket error:', error);
        setMessage('Real-time connection error');
      };
      
      ws.onclose = () => {
        console.log('Disconnected from real-time channel');
        setCurrentRealtimeConnection('none');
      };
      
      wsRef.current = ws;
    } catch (error) {
      console.error('Failed to establish WebSocket connection:', error);
      setMessage('Failed to connect to real-time updates');
    }
  };

  const disconnectRealtimeChannel = () => {
    if (wsRef.current?.readyState === WebSocket.OPEN) {
      wsRef.current.close();
    }
    wsRef.current = null;
  };

  const loadTripList = async () => {
    try {
      const trips = await fetchJson<TripRecord[]>(`${api.trip}/trips`);
      setTripList(trips);
    } catch (error) {
      console.error(error);
    }
  };

  const fetchAvailableDrivers = async () => {
    try {
      const drivers = await fetchJson<DriverProfile[]>(`${api.driver}/drivers/available`);
      setAvailableDrivers(drivers);
    } catch (error) {
      console.error(error);
    }
  };

  const fetchNotifications = async () => {
    try {
      const notifs = await fetchJson<any[]>(`${api.notification}/notifications`);
      setNotifications(notifs);
    } catch (error) {
      console.error(error);
    }
  };

  const registerDriver = async () => {
    try {
      const id = driverId || crypto.randomUUID();
      setDriverId(id);
      await fetchJson(`${api.driver}/drivers`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ driverId: id, name: driverName, vehicle, available: true, latitude: pickupLatitude, longitude: pickupLongitude })
      });
      setMessage('Driver registered successfully.');
      
      // Phase 3: Connect to real-time channel
      connectRealtimeChannel(id, 'driver');
      fetchAvailableDrivers();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : 'Failed to register driver');
    }
  };

  const requestRide = async () => {
    try {
      const rider = riderId || `rider-${crypto.randomUUID()}`;
      setRiderId(rider);
      await fetchJson(`${api.rider}/rides`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ riderId: rider, pickupLatitude, pickupLongitude, destinationLatitude, destinationLongitude })
      });
      setMessage('Ride requested successfully.');
      
      // Phase 3: Connect to real-time channel
      connectRealtimeChannel(rider, 'rider');
      
      setTimeout(() => {
        loadTripList();
        fetchNotifications();
      }, 500);
    } catch (error) {
      setMessage(error instanceof Error ? error.message : 'Ride request failed');
    }
  };

  const startTrip = async (tripId: string) => {
    try {
      await fetchJson(`${api.trip}/trips/${tripId}/start`, { method: 'POST' });
      setMessage('Trip started.');
      loadTripList();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : 'Unable to start trip');
    }
  };

  const completeTrip = async (tripId: string) => {
    try {
      await fetchJson(`${api.trip}/trips/${tripId}/complete`, { method: 'POST' });
      setMessage('Trip completed.');
      loadTripList();
      fetchNotifications();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : 'Unable to complete trip');
    }
  };

  // Phase 3: Cancel ride
  const cancelRide = async (tripId: string) => {
    try {
      const reason = prompt('Reason for cancellation:') || 'User cancelled';
      const cancelledBy = currentRealtimeConnection === 'rider' ? riderId : driverId;
      
      const response = await fetchJson(`${api.trip}/trips/${tripId}/cancel?cancelledBy=${cancelledBy}&reason=${encodeURIComponent(reason)}`, 
        { method: 'POST' });
      
      setMessage('Ride cancelled.');
      loadTripList();
      fetchNotifications();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : 'Unable to cancel ride');
    }
  };

  return (
    <div className="app-shell">
      <header>
        <h1>🚗 RideSharing Prototype - Phase 3 & 4</h1>
        <nav>
          <button onClick={() => setActiveTab('rider')} className={activeTab === 'rider' ? 'active' : ''}>Rider</button>
          <button onClick={() => setActiveTab('driver')} className={activeTab === 'driver' ? 'active' : ''}>Driver</button>
          <button onClick={() => setActiveTab('trips')} className={activeTab === 'trips' ? 'active' : ''}>Trips & Notifications</button>
        </nav>
        {currentRealtimeConnection !== 'none' && (
          <div className="connection-status">
            ✅ Live updates connected ({currentRealtimeConnection})
          </div>
        )}
      </header>

      <main>
        {message && <div className="toast">{message}</div>}

        {activeTab === 'rider' && (
          <section>
            <h2>Request a Ride</h2>
            <div className="form-grid">
              <label>Rider ID<input value={riderId} onChange={(e) => setRiderId(e.target.value)} /></label>
              <label>Pickup Latitude<input type="number" value={pickupLatitude} onChange={(e) => setPickupLatitude(Number(e.target.value))} /></label>
              <label>Pickup Longitude<input type="number" value={pickupLongitude} onChange={(e) => setPickupLongitude(Number(e.target.value))} /></label>
              <label>Destination Latitude<input type="number" value={destinationLatitude} onChange={(e) => setDestinationLatitude(Number(e.target.value))} /></label>
              <label>Destination Longitude<input type="number" value={destinationLongitude} onChange={(e) => setDestinationLongitude(Number(e.target.value))} /></label>
            </div>
            <button onClick={requestRide}>Request Ride 🚀</button>
            
            {/* Phase 3: Show nearby drivers with live location */}
            <div className="summary-box">
              <h3>Available Drivers</h3>
              <p>Available: {availableDrivers.length}</p>
              <ul>
                {availableDrivers.map((driver) => {
                  const liveLocation = driverLocations.get(driver.driverId);
                  const lat = liveLocation?.latitude ?? driver.latitude;
                  const lon = liveLocation?.longitude ?? driver.longitude;
                  return (
                    <li key={driver.driverId}>
                      {driver.name} ({driver.vehicle}) 
                      <br />
                      📍 {lat.toFixed(4)}, {lon.toFixed(4)}
                      {liveLocation && ' ✨ Live'}
                    </li>
                  );
                })}
              </ul>
            </div>
          </section>
        )}

        {activeTab === 'driver' && (
          <section>
            <h2>Driver Dashboard</h2>
            <div className="form-grid">
              <label>Driver ID<input value={driverId} onChange={(e) => setDriverId(e.target.value)} /></label>
              <label>Name<input value={driverName} onChange={(e) => setDriverName(e.target.value)} /></label>
              <label>Vehicle<input value={vehicle} onChange={(e) => setVehicle(e.target.value)} /></label>
              <label>Latitude<input type="number" value={pickupLatitude} onChange={(e) => setPickupLatitude(Number(e.target.value))} step="0.0001" /></label>
              <label>Longitude<input type="number" value={pickupLongitude} onChange={(e) => setPickupLongitude(Number(e.target.value))} step="0.0001" /></label>
            </div>
            <button onClick={registerDriver}>Register Driver 👨‍💼</button>
            
            {/* Phase 3: Show driver's real-time status */}
            {currentRealtimeConnection === 'driver' && (
              <div className="driver-status-box">
                <h3>Your Live Status</h3>
                <p>Status: <strong>Connected & Broadcasting</strong></p>
                <p>Current Location: {pickupLatitude.toFixed(4)}, {pickupLongitude.toFixed(4)}</p>
                <small>Your location is being streamed to active riders in real-time</small>
              </div>
            )}
          </section>
        )}

        {activeTab === 'trips' && (
          <section>
            <h2>Trip Status & Live Updates</h2>
            <button onClick={loadTripList}>🔄 Refresh Trips</button>
            
            <div className="trip-list">
              {tripList.length === 0 ? (
                <p>No trips yet.</p>
              ) : (
                tripList.map((trip) => (
                  <div className={`trip-card trip-${trip.status.toLowerCase()}`} key={trip.tripId}>
                    <p><strong>Trip:</strong> {trip.tripId.substring(0, 8)}...</p>
                    <p><strong>Status:</strong> {trip.status}</p>
                    <p><strong>Rider:</strong> {trip.riderId}</p>
                    <p><strong>Driver:</strong> {trip.driverId.substring(0, 8)}...</p>
                    <p><strong>Fare:</strong> ${trip.fare}</p>
                    
                    {/* Phase 3: Show live driver location for active trips */}
                    {trip.status !== 'Completed' && trip.status !== 'Cancelled' && driverLocations.has(trip.driverId) && (
                      <div className="live-location">
                        📍 Driver: {driverLocations.get(trip.driverId)?.latitude.toFixed(4)}, {driverLocations.get(trip.driverId)?.longitude.toFixed(4)}
                      </div>
                    )}
                    
                    {trip.status === 'Assigned' && (
                      <>
                        <button onClick={() => startTrip(trip.tripId)}>▶️ Start Trip</button>
                        <button onClick={() => cancelRide(trip.tripId)} className="btn-danger">❌ Cancel</button>
                      </>
                    )}
                    {trip.status === 'Started' && (
                      <>
                        <button onClick={() => completeTrip(trip.tripId)}>✅ Complete Trip</button>
                        <button onClick={() => cancelRide(trip.tripId)} className="btn-danger">❌ Cancel</button>
                      </>
                    )}
                  </div>
                ))
              )}
            </div>

            <section className="notifications-section">
              <h3>📬 Live Notifications (Real-time)</h3>
              <button onClick={fetchNotifications}>🔄 Manual Refresh</button>
              <div className="notifications-list">
                {notifications.length === 0 ? (
                  <p>No notifications yet. Try booking a ride!</p>
                ) : (
                  notifications.map((notification, index) => (
                    <div className="notification-item" key={index}>
                      <h4>{notification.title}</h4>
                      <p>{notification.message}</p>
                      <small>{new Date(notification.createdAt).toLocaleTimeString()}</small>
                    </div>
                  ))
                )}
              </div>
            </section>
          </section>
        )}
      </main>
    </div>
  );
}

export default App;
